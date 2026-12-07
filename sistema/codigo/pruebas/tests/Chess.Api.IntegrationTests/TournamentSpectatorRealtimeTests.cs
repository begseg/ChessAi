using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Threading.Channels;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class TournamentSpectatorRealtimeTests
{
    [Fact]
    public async Task ConsolidatedLiveState_RemainsConsistentUnderParallelReadersAndMultipleGames()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var fixture = await SeedGamesAsync(factory);

        var reads = await Task.WhenAll(Enumerable.Range(0, 24).Select(_ =>
            client.GetFromJsonAsync<TournamentLiveStateDto>($"/api/v1/public/tournaments/{fixture.PublicTournament.Id}/live")));
        Assert.All(reads, snapshot =>
        {
            Assert.NotNull(snapshot);
            Assert.Equal(4, snapshot!.RegisteredPlayers);
            Assert.Equal(4, snapshot.ActiveParticipants);
            Assert.Equal(2, snapshot.ActiveGames);
            Assert.Equal(4, snapshot.Players.Count);
            Assert.Equal(2, snapshot.Games.Count);
            Assert.All(snapshot.Players, player => Assert.Equal("Playing", player.Status));
            Assert.All(snapshot.Games, game => Assert.Equal(1500, game.WhiteRating));
        });

        await Task.WhenAll(
            MoveAsync(client, fixture.PublicGame.Id, fixture.White.Id, 0, "e2", "e4"),
            MoveAsync(client, fixture.SecondPublicGame.Id, fixture.SecondWhite.Id, 0, "d2", "d4"));
        var recovered = await client.GetFromJsonAsync<TournamentLiveStateDto>($"/api/v1/public/tournaments/{fixture.PublicTournament.Id}/live");
        Assert.NotNull(recovered);
        Assert.Equal(2, recovered!.TotalMoves);
        Assert.All(recovered.Games, game => Assert.Equal(1, game.ExpectedPly));
        Assert.Equal(2, recovered.Games.Select(game => game.GameId).Distinct().Count());
    }

    [Fact]
    public async Task PublicTournamentSpectator_RecoversPersistedSnapshotAfterDisconnectAndResumesDelivery()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var fixture = await SeedGamesAsync(factory);
        await using var firstConnection = CreateConnection(factory);
        await using var secondConnection = CreateConnection(factory);
        var firstEvents = ReceiveEvents(firstConnection);
        var secondEvents = ReceiveEvents(secondConnection);

        await Task.WhenAll(firstConnection.StartAsync(), secondConnection.StartAsync());
        try
        {
            await Task.WhenAll(
                firstConnection.InvokeAsync("JoinSpectatorGame", fixture.PublicTournament.Id, fixture.PublicGame.Id),
                secondConnection.InvokeAsync("JoinSpectatorGame", fixture.PublicTournament.Id, fixture.PublicGame.Id));
            await Assert.ThrowsAsync<HubException>(() => firstConnection.InvokeAsync("JoinSpectatorGame", fixture.PrivateTournament.Id, fixture.PrivateGame.Id));

            var first = await MoveAsync(client, fixture.PublicGame.Id, fixture.White.Id, 0, "e2", "e4");

            var deliveries = await Task.WhenAll(
                firstEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)),
                secondEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)));
            AssertDelivery(first, deliveries);

            await secondConnection.StopAsync();
            var second = await MoveAsync(client, fixture.PublicGame.Id, fixture.Black.Id, 1, "e7", "e5");
            AssertDelivery(second, [await firstEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10))]);

            var snapshot = await client.GetFromJsonAsync<TournamentSpectatorGameDto>($"/api/v1/public/tournaments/{fixture.PublicTournament.Id}/games/{fixture.PublicGame.Id}");
            Assert.NotNull(snapshot);
            Assert.Equal(second.Revision, snapshot!.Revision);
            Assert.Equal(15, snapshot.SpectatorDelaySeconds);
            Assert.Empty(snapshot.Moves);
            Assert.NotNull(snapshot.NextVisibleAtUtc);

            await secondConnection.StartAsync();
            await secondConnection.InvokeAsync("JoinSpectatorGame", fixture.PublicTournament.Id, fixture.PublicGame.Id);
            var third = await MoveAsync(client, fixture.PublicGame.Id, fixture.White.Id, 2, "g1", "f3");
            var resumedDeliveries = await Task.WhenAll(
                firstEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)),
                secondEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)));
            AssertDelivery(third, resumedDeliveries);
        }
        finally
        {
            await Task.WhenAll(firstConnection.StopAsync(), secondConnection.StopAsync());
        }
    }

    private static async Task<Fixture> SeedGamesAsync(PublicApiFactory factory)
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"spectator-white-{Guid.NewGuid():N}@local.test", "Blancas públicas", now);
        var black = UserAccount.Create($"spectator-black-{Guid.NewGuid():N}@local.test", "Negras públicas", now);
        var secondWhite = UserAccount.Create($"spectator-second-white-{Guid.NewGuid():N}@local.test", "Blancas públicas dos", now);
        var secondBlack = UserAccount.Create($"spectator-second-black-{Guid.NewGuid():N}@local.test", "Negras públicas dos", now);
        var privateWhite = UserAccount.Create($"spectator-private-white-{Guid.NewGuid():N}@local.test", "Blancas privadas", now);
        var privateBlack = UserAccount.Create($"spectator-private-black-{Guid.NewGuid():N}@local.test", "Negras privadas", now);
        var publicTournament = Tournament.Create($"PUBLIC-{Guid.NewGuid():N}", "Torneo público", now.AddHours(-1), now.AddDays(1), "Swiss", "Classical", "Standard", 300, 0, 1, 0, 3000, 2, 8, "Public");
        var privateTournament = Tournament.Create($"PRIVATE-{Guid.NewGuid():N}", "Torneo privado", now.AddHours(-1), now.AddDays(1), "Swiss", "Classical", "Standard", 300, 0, 1, 0, 3000, 2, 8, "Private");
        var publicRound = TournamentRound.Create(publicTournament.Id, 1, now);
        var privateRound = TournamentRound.Create(privateTournament.Id, 1, now);
        const string initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var publicGame = Game.Create(white.Id, black.Id, "standard", "5+0", 300_000, initialFen, now);
        var secondPublicGame = Game.Create(secondWhite.Id, secondBlack.Id, "standard", "5+0", 300_000, initialFen, now);
        var privateGame = Game.Create(privateWhite.Id, privateBlack.Id, "standard", "5+0", 300_000, initialFen, now);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(white, black, secondWhite, secondBlack, privateWhite, privateBlack);
        db.Tournaments.AddRange(publicTournament, privateTournament);
        db.TournamentRounds.AddRange(publicRound, privateRound);
        db.Games.AddRange(publicGame, secondPublicGame, privateGame);
        db.TournamentParticipants.AddRange(
            TournamentParticipant.Create(publicTournament.Id, white.Id),
            TournamentParticipant.Create(publicTournament.Id, black.Id),
            TournamentParticipant.Create(publicTournament.Id, secondWhite.Id),
            TournamentParticipant.Create(publicTournament.Id, secondBlack.Id));
        db.TournamentPairings.AddRange(
            TournamentPairing.Create(publicTournament.Id, publicRound.Id, white.Id, black.Id, publicGame.Id, now),
            TournamentPairing.Create(publicTournament.Id, publicRound.Id, secondWhite.Id, secondBlack.Id, secondPublicGame.Id, now),
            TournamentPairing.Create(privateTournament.Id, privateRound.Id, privateWhite.Id, privateBlack.Id, privateGame.Id, now));
        await db.SaveChangesAsync();
        return new Fixture(white, black, secondWhite, secondBlack, publicTournament, publicGame, secondPublicGame, privateTournament, privateGame);
    }

    private static async Task<GameDto> MoveAsync(HttpClient client, Guid gameId, Guid playerId, int expectedPly, string from, string to)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{gameId}/moves")
        {
            Content = JsonContent.Create(new MakeGameMoveRequest(Guid.NewGuid(), expectedPly, from, to, null))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(playerId));
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GameDto>())!;
    }

    private static void AssertDelivery(GameDto persisted, IEnumerable<RealtimeEventEnvelope<TournamentSpectatorChangeDto>> deliveries)
    {
        Assert.All(deliveries, envelope =>
        {
            Assert.Equal("tournament.game_changed", envelope.EventName);
            Assert.Equal(1, envelope.Version);
            Assert.Contains($"game:{persisted.Id:N}:{persisted.Revision}", envelope.EventId, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(persisted.Revision, envelope.Payload.Revision);
            Assert.Equal(persisted.Id, envelope.Payload.GameId);
        });
    }

    private static Channel<RealtimeEventEnvelope<TournamentSpectatorChangeDto>> ReceiveEvents(HubConnection connection)
    {
        var events = Channel.CreateUnbounded<RealtimeEventEnvelope<TournamentSpectatorChangeDto>>();
        connection.On<RealtimeEventEnvelope<TournamentSpectatorChangeDto>>("tournament.game_changed", message => events.Writer.TryWrite(message));
        return events;
    }

    private static HubConnection CreateConnection(PublicApiFactory factory) => new HubConnectionBuilder()
        .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/tournament-spectators"), options =>
        {
            options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
        })
        .Build();

    private static string CreateToken(Guid subject)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()),
            new Claim("session_version", "0"),
            new Claim(ClaimTypes.Role, SystemRole.Player.ToString())
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }

    private sealed record Fixture(UserAccount White, UserAccount Black, UserAccount SecondWhite, UserAccount SecondBlack, Tournament PublicTournament, Game PublicGame, Game SecondPublicGame, Tournament PrivateTournament, Game PrivateGame);
}
