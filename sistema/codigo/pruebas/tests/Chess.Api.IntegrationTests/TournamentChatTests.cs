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
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class TournamentChatTests
{
    [Fact]
    public async Task Chat_PersistsPagesModeratesAndEnforcesParticipantLifecycle()
    {
        using var factory = new PublicApiFactory();
        using var anonymous = factory.CreateClient();
        var fixture = await SeedAsync(factory);
        using var player = Client(factory, fixture.Player.Id);
        using var withdrawn = Client(factory, fixture.Withdrawn.Id);
        using var outsider = Client(factory, fixture.Outsider.Id);
        using var admin = Client(factory, fixture.Admin.Id, SystemRole.Administrator);

        var empty = await anonymous.GetFromJsonAsync<TournamentChatPageDto>($"/api/v1/public/tournaments/{fixture.Tournament.Id}/chat");
        Assert.NotNull(empty); Assert.Empty(empty!.Items);

        var commandId = Guid.NewGuid();
        var sent = await PostAsync(player, fixture.Tournament.Id, commandId, "Hola torneo");
        var duplicate = await PostAsync(player, fixture.Tournament.Id, commandId, "Hola torneo");
        Assert.Equal(sent.Id, duplicate.Id);

        using var denied = await withdrawn.PostAsJsonAsync($"/api/v1/tournaments/{fixture.Tournament.Id}/chat", new SendTournamentChatMessageRequest(Guid.NewGuid(), "No debo entrar"));
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using var outsiderDenied = await outsider.PostAsJsonAsync($"/api/v1/tournaments/{fixture.Tournament.Id}/chat", new SendTournamentChatMessageRequest(Guid.NewGuid(), "Tampoco debo entrar"));
        Assert.Equal(HttpStatusCode.Forbidden, outsiderDenied.StatusCode);

        using var privateAnonymous = await anonymous.GetAsync($"/api/v1/public/tournaments/{fixture.PrivateTournament.Id}/chat");
        Assert.Equal(HttpStatusCode.NotFound, privateAnonymous.StatusCode);
        var invitedPrivate = await player.GetFromJsonAsync<TournamentChatPageDto>($"/api/v1/tournaments/{fixture.PrivateTournament.Id}/chat");
        Assert.NotNull(invitedPrivate); Assert.Empty(invitedPrivate!.Items);

        using var finishedWrite = await player.PostAsJsonAsync($"/api/v1/tournaments/{fixture.FinishedTournament.Id}/chat", new SendTournamentChatMessageRequest(Guid.NewGuid(), "Ya cerró"));
        Assert.Equal(HttpStatusCode.Conflict, finishedWrite.StatusCode);
        var finishedHistory = await anonymous.GetFromJsonAsync<TournamentChatPageDto>($"/api/v1/public/tournaments/{fixture.FinishedTournament.Id}/chat");
        Assert.NotNull(finishedHistory); Assert.Empty(finishedHistory!.Items);

        var page = await anonymous.GetFromJsonAsync<TournamentChatPageDto>($"/api/v1/public/tournaments/{fixture.Tournament.Id}/chat?limit=1");
        Assert.Single(page!.Items); Assert.Equal("Hola torneo", page.Items.Single().Text);

        using var deletedResponse = await admin.DeleteAsync($"/api/v1/tournaments/{fixture.Tournament.Id}/chat/{sent.Id}");
        Assert.Equal(HttpStatusCode.OK, deletedResponse.StatusCode);
        var deleted = await deletedResponse.Content.ReadFromJsonAsync<TournamentChatMessageDto>();
        Assert.True(deleted!.IsDeleted); Assert.Null(deleted.Text); Assert.True(deleted.CanModerate);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Single(db.TournamentChatMessages);
    }

    [Fact]
    public async Task Chat_RealtimeSignalsChange_AndHttpHistoryRecoversAfterReconnect()
    {
        using var factory = new PublicApiFactory();
        var fixture = await SeedAsync(factory);
        using var player = Client(factory, fixture.Player.Id);
        await using var connection = Connection(factory, fixture.Player.Id);
        var events = Channel.CreateUnbounded<RealtimeEventEnvelope<TournamentChatChangeDto>>();
        connection.On<RealtimeEventEnvelope<TournamentChatChangeDto>>("tournament.chat_changed", value => events.Writer.TryWrite(value));
        await connection.StartAsync();
        await connection.InvokeAsync("JoinTournamentChat", fixture.Tournament.Id);

        var first = await PostAsync(player, fixture.Tournament.Id, Guid.NewGuid(), "Primero");
        var delivery = await events.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal("tournament.chat_changed", delivery.EventName); Assert.Equal(first.Id, delivery.Payload.MessageId);

        await connection.StopAsync();
        await Task.Delay(800);
        var second = await PostAsync(player, fixture.Tournament.Id, Guid.NewGuid(), "Segundo");
        var recovered = await player.GetFromJsonAsync<TournamentChatPageDto>($"/api/v1/tournaments/{fixture.Tournament.Id}/chat");
        Assert.Equal([first.Id, second.Id], recovered!.Items.Select(x => x.Id));

        await connection.StartAsync();
        await connection.InvokeAsync("JoinTournamentChat", fixture.Tournament.Id);
        await Task.Delay(800);
        var third = await PostAsync(player, fixture.Tournament.Id, Guid.NewGuid(), "Tercero");
        Assert.Equal(third.Id, (await events.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10))).Payload.MessageId);
    }

    private static async Task<Fixture> SeedAsync(PublicApiFactory factory)
    {
        var now = DateTimeOffset.UtcNow;
        var player = UserAccount.Create($"chat-player-{Guid.NewGuid():N}@local.test", "Participante", now);
        var withdrawn = UserAccount.Create($"chat-withdrawn-{Guid.NewGuid():N}@local.test", "Retirado", now);
        var admin = UserAccount.Create($"chat-admin-{Guid.NewGuid():N}@local.test", "Administrador", now); admin.AddRole(SystemRole.Administrator, now);
        var outsider = UserAccount.Create($"chat-outsider-{Guid.NewGuid():N}@local.test", "Externo", now);
        var tournament = Tournament.Create($"CHAT-{Guid.NewGuid():N}", "Torneo con chat", now.AddHours(1), now.AddDays(1), "Swiss", "Blitz", "Standard", 300, 0, 1, 0, 3000, 2, 20, "Public");
        var privateTournament = Tournament.Create($"PRIVATE-CHAT-{Guid.NewGuid():N}", "Chat privado", now.AddHours(1), now.AddDays(1), "Swiss", "Blitz", "Standard", 300, 0, 1, 0, 3000, 2, 20, "Private");
        var finishedTournament = Tournament.Create($"FINISHED-CHAT-{Guid.NewGuid():N}", "Chat finalizado", now.AddHours(-2), now.AddHours(-1), "Swiss", "Blitz", "Standard", 300, 0, 1, 0, 3000, 2, 20, "Public"); finishedTournament.Start(); finishedTournament.Finish();
        var active = TournamentParticipant.Create(tournament.Id, player.Id);
        var inactive = TournamentParticipant.Create(tournament.Id, withdrawn.Id); inactive.Withdraw();
        var finishedParticipant = TournamentParticipant.Create(finishedTournament.Id, player.Id);
        var invitation = TournamentInvitation.Create(privateTournament.Id, "hash", admin.Id, now, now.AddHours(2)); invitation.Redeem(player.Id, now);
        using var scope = factory.Services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(player, withdrawn, admin, outsider); db.Tournaments.AddRange(tournament, privateTournament, finishedTournament); db.TournamentParticipants.AddRange(active, inactive, finishedParticipant); db.TournamentInvitations.Add(invitation); await db.SaveChangesAsync();
        return new Fixture(player, withdrawn, admin, outsider, tournament, privateTournament, finishedTournament);
    }

    private static async Task<TournamentChatMessageDto> PostAsync(HttpClient client, Guid tournamentId, Guid commandId, string text)
    {
        using var response = await client.PostAsJsonAsync($"/api/v1/tournaments/{tournamentId}/chat", new SendTournamentChatMessageRequest(commandId, text));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TournamentChatMessageDto>())!;
    }

    private static HttpClient Client(PublicApiFactory factory, Guid id, SystemRole role = SystemRole.Player)
    { var client = factory.CreateClient(); client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(id, role)); return client; }
    private static HubConnection Connection(PublicApiFactory factory, Guid id) => new HubConnectionBuilder().WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/tournament-chat"), options => { options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler(); options.Transports = HttpTransportType.LongPolling; options.AccessTokenProvider = () => Task.FromResult<string?>(Token(id, SystemRole.Player)); }).Build();
    private static string Token(Guid subject, SystemRole role)
    {
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()), new Claim("session_version", "0"), new Claim(ClaimTypes.Role, role.ToString()) };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }
    private sealed record Fixture(UserAccount Player, UserAccount Withdrawn, UserAccount Admin, UserAccount Outsider, Tournament Tournament, Tournament PrivateTournament, Tournament FinishedTournament);
}
