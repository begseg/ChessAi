using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Threading.Channels;
using Chess.Contracts.V1;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class GameRealtimeTests
{
    [Fact]
    public async Task GameSnapshots_ProjectParticipantNamesAndOnlyManagedAvatars()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, _) = await SeedPlayersAsync(factory);
        var managedAvatar = $"/uploads/avatars/{white.Id:N}/avatar.webp";
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            var persistedWhite = await db.Users.SingleAsync(item => item.Id == white.Id);
            persistedWhite.SetManagedAvatar(managedAvatar, DateTimeOffset.UtcNow);
            var blackPreferences = UserPreference.Create(black.Id, DateTimeOffset.UtcNow);
            blackPreferences.UpdateAppearance(null, null, null, null, 1.25m, BoardCoordinatePreference.Inner, false, true, DateTimeOffset.UtcNow);
            db.UserPreferences.Add(blackPreferences);
            await db.SaveChangesAsync();
        }

        var game = await CreateGameAsync(client, white.Id, black.Id);

        Assert.Equal(white.Id, game.WhitePlayer.UserId);
        Assert.Equal("Blancas en vivo", game.WhitePlayer.DisplayName);
        Assert.Equal(managedAvatar, game.WhitePlayer.AvatarUrl);
        Assert.Equal(black.Id, game.BlackPlayer.UserId);
        Assert.Equal("Negras en vivo", game.BlackPlayer.DisplayName);
        Assert.Null(game.BlackPlayer.AvatarUrl);
        Assert.Equal(1.25m, game.BlackBoardAppearance.PieceSize);
        Assert.Equal("Inner", game.BlackBoardAppearance.BoardCoordinates);
        Assert.Equal(1m, game.WhiteBoardAppearance.PieceSize);
        Assert.Equal("Outer", game.WhiteBoardAppearance.BoardCoordinates);
        Assert.NotEqual(default, game.CreatedAtUtc);
        Assert.NotNull(game.StartedAtUtc);
        Assert.Null(game.FinishedAtUtc);
    }

    [Fact]
    public async Task DirectGame_CapturesValidatedCustomInitialFenAndDurableRecordMetadata()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, _) = await SeedPlayersAsync(factory);
        const string customFen = "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
        {
            Content = JsonContent.Create(new CreateGameRequest(black.Id, "5+0", Variant: "handicap", InitialFen: customFen))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(white.Id));

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var game = await response.Content.ReadFromJsonAsync<GameDto>();
        Assert.NotNull(game);
        Assert.Equal(customFen, game!.InitialFen);
        Assert.Equal(customFen, game.CurrentFen);
        Assert.Equal("Direct", game.Origin);
        Assert.False(game.IsRated);
        Assert.Equal("White", game.ActiveColor);
        Assert.Null(game.LastMoveAtUtc);
    }

    [Fact]
    public async Task MoveCommand_RejectsReusingAnIdempotencyKeyForDifferentPayload()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, _) = await SeedPlayersAsync(factory);
        var game = await CreateGameAsync(client, white.Id, black.Id);
        var commandId = Guid.NewGuid();

        using (var accepted = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/moves")
        {
            Content = JsonContent.Create(new MakeGameMoveRequest(commandId, 0, "e2", "e4", null))
        })
        {
            accepted.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(white.Id));
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(accepted)).StatusCode);
        }

        using var alteredRetry = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/moves")
        {
            Content = JsonContent.Create(new MakeGameMoveRequest(commandId, 0, "d2", "d4", null))
        };
        alteredRetry.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(white.Id));

        var conflict = await client.SendAsync(alteredRetry);

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Contains("game.command_conflict", await conflict.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        using var replayRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{game.Id}");
        replayRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(white.Id));
        var replay = await (await client.SendAsync(replayRequest)).Content.ReadFromJsonAsync<GameDto>();
        Assert.NotNull(replay);
        Assert.Equal(1, replay!.ExpectedPly);
        Assert.Single(replay.Moves);
        Assert.Equal("e2", replay.Moves.Single().From);
        Assert.Equal("e4", replay.Moves.Single().To);
    }

    [Fact]
    public async Task InvalidMove_PersistsElapsedClockInsteadOfDiscardingIt()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"clock-invalid-white-{Guid.NewGuid():N}@local.test", "Blancas reloj inválido", now);
        var black = UserAccount.Create($"clock-invalid-black-{Guid.NewGuid():N}@local.test", "Negras reloj inválido", now);
        var startedAt = now.AddSeconds(-2);
        var game = Chess.Domain.Games.Game.Create(white.Id, black.Id, "standard", "5+0", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", startedAt);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(white, black);
            db.Games.Add(game);
            await db.SaveChangesAsync();
        }

        using var invalid = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/moves")
        {
            Content = JsonContent.Create(new MakeGameMoveRequest(Guid.NewGuid(), 0, "e2", "e5", null))
        };
        invalid.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(white.Id));

        var response = await client.SendAsync(invalid);

        Assert.False(response.IsSuccessStatusCode);
        using var verification = factory.Services.CreateScope();
        var persisted = await verification.ServiceProvider.GetRequiredService<ChessDbContext>().Games.SingleAsync(item => item.Id == game.Id);
        Assert.InRange(persisted.WhiteTimeMs, 0, 299_999);
        Assert.True(persisted.ClockStartedAtUtc > startedAt);
        Assert.Equal(0, persisted.ExpectedPly);
    }

    [Fact]
    public async Task RoleInvalidation_EvictsExistingGameMembershipAndRejectsStaleReconnect()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, _) = await SeedPlayersAsync(factory);
        var administrator = UserAccount.Create($"game-revoke-admin-{Guid.NewGuid():N}@local.test", "Admin juego", DateTimeOffset.UtcNow);
        administrator.AddRole(SystemRole.Administrator, DateTimeOffset.UtcNow);
        using (var setup = factory.Services.CreateScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(administrator);
            await db.SaveChangesAsync();
        }
        var game = await CreateGameAsync(client, white.Id, black.Id);
        await using var whiteConnection = CreateConnection(factory, CreateToken(white.Id));
        await using var blackConnection = CreateConnection(factory, CreateToken(black.Id));
        var whiteEvents = ReceiveGames(whiteConnection); var blackEvents = ReceiveGames(blackConnection);
        var whiteRevocations = ReceiveRevocations(whiteConnection);
        await Task.WhenAll(whiteConnection.StartAsync(), blackConnection.StartAsync());
        try
        {
            await Task.WhenAll(whiteConnection.InvokeAsync("JoinGame", game.Id), blackConnection.InvokeAsync("JoinGame", game.Id));
            var opening = await MoveAsync(client, game.Id, white.Id, 0, "e2", "e4");
            await AssertDeliveryAsync(opening, await ReadEventAsync(whiteEvents.Reader), await ReadEventAsync(blackEvents.Reader));
            using (var update = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{white.Id}/roles") { Content = JsonContent.Create(new UpdateUserRolesRequest([SystemRole.Player.ToString()])) })
            {
                update.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(administrator.Id, SystemRole.Administrator));
                Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(update)).StatusCode);
            }
            await ReadRevocationAsync(whiteRevocations.Reader);
            var reply = await MoveAsync(client, game.Id, black.Id, 1, "e7", "e5");
            await AssertDeliveryAsync(reply, await ReadEventAsync(blackEvents.Reader));
            await Task.Delay(300);
            Assert.False(whiteEvents.Reader.TryPeek(out _), "A session-revoked player must leave the private game group before later delivery.");
            await whiteConnection.StopAsync();
            await Assert.ThrowsAsync<HttpRequestException>(() => whiteConnection.StartAsync());
        }
        finally { await Task.WhenAll(whiteConnection.StopAsync(), blackConnection.StopAsync()); }
    }

    [Fact]
    public async Task TournamentGame_ResumesClockOnlyAfterBothPlayersJoinItsRealtimeRoom()
    {
        using var factory = new PublicApiFactory();
        var (white, black, _) = await SeedPlayersAsync(factory);
        var createdAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        var game = Chess.Domain.Games.Game.Create(
            white.Id,
            black.Id,
            "standard",
            "5+0",
            300_000,
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            createdAt,
            origin: "Tournament");
        game.PauseClock(createdAt);
        using (var setup = factory.Services.CreateScope())
        {
            setup.ServiceProvider.GetRequiredService<ChessDbContext>().Games.Add(game);
            await setup.ServiceProvider.GetRequiredService<ChessDbContext>().SaveChangesAsync();
        }

        await using var whiteConnection = CreateConnection(factory, CreateToken(white.Id));
        await using var blackConnection = CreateConnection(factory, CreateToken(black.Id));
        await Task.WhenAll(whiteConnection.StartAsync(), blackConnection.StartAsync());
        try
        {
            await whiteConnection.InvokeAsync("JoinGame", game.Id);
            using (var firstVerification = factory.Services.CreateScope())
            {
                var waiting = await firstVerification.ServiceProvider.GetRequiredService<ChessDbContext>()
                    .Games.AsNoTracking().SingleAsync(item => item.Id == game.Id);
                Assert.True(waiting.IsClockPaused);
                Assert.Equal(300_000, waiting.WhiteTimeMs);
                Assert.Equal(300_000, waiting.BlackTimeMs);
            }

            var resumedAfter = DateTimeOffset.UtcNow.AddSeconds(-5);
            await blackConnection.InvokeAsync("JoinGame", game.Id);
            using var secondVerification = factory.Services.CreateScope();
            var resumed = await secondVerification.ServiceProvider.GetRequiredService<ChessDbContext>()
                .Games.AsNoTracking().SingleAsync(item => item.Id == game.Id);
            Assert.False(resumed.IsClockPaused);
            Assert.True(resumed.ClockStartedAtUtc >= resumedAfter);
            Assert.Equal(300_000, resumed.WhiteTimeMs);
            Assert.Equal(300_000, resumed.BlackTimeMs);
        }
        finally
        {
            await Task.WhenAll(whiteConnection.StopAsync(), blackConnection.StopAsync());
        }
    }

    [Fact]
    public async Task GameReconnect_RecoversSnapshotAndResumesPrivateRealtimeDelivery()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, outsider) = await SeedPlayersAsync(factory);
        var game = await CreateGameAsync(client, white.Id, black.Id);

        await using var whiteConnection = CreateConnection(factory, CreateToken(white.Id));
        await using var blackConnection = CreateConnection(factory, CreateToken(black.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(outsider.Id));
        var whiteEvents = ReceiveGames(whiteConnection);
        var blackEvents = ReceiveGames(blackConnection);

        await Task.WhenAll(whiteConnection.StartAsync(), blackConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(whiteConnection.InvokeAsync("JoinGame", game.Id), blackConnection.InvokeAsync("JoinGame", game.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("JoinGame", game.Id));

            var first = await MoveAsync(client, game.Id, white.Id, 0, "e2", "e4");
            await AssertDeliveryAsync(first, await ReadEventAsync(whiteEvents.Reader), await ReadEventAsync(blackEvents.Reader));

            await blackConnection.StopAsync();
            var second = await MoveAsync(client, game.Id, black.Id, 1, "e7", "e5");
            await AssertDeliveryAsync(second, await ReadEventAsync(whiteEvents.Reader));

            using var snapshotRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{game.Id}");
            snapshotRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(black.Id));
            var snapshotResponse = await client.SendAsync(snapshotRequest);
            Assert.Equal(HttpStatusCode.OK, snapshotResponse.StatusCode);
            var recovered = await snapshotResponse.Content.ReadFromJsonAsync<GameDto>();
            Assert.NotNull(recovered);
            Assert.Equal(second.Revision, recovered!.Revision);
            Assert.Equal(second.ExpectedPly, recovered.ExpectedPly);
            Assert.Equal(["e2", "e7"], recovered.Moves.Select(item => item.From).ToArray());

            await blackConnection.StartAsync();
            await blackConnection.InvokeAsync("JoinGame", game.Id);
            var third = await MoveAsync(client, game.Id, white.Id, 2, "g1", "f3");
            await AssertDeliveryAsync(third, await ReadEventAsync(whiteEvents.Reader), await ReadEventAsync(blackEvents.Reader));
        }
        finally
        {
            await Task.WhenAll(whiteConnection.StopAsync(), blackConnection.StopAsync(), outsiderConnection.StopAsync());
        }
    }

    [Fact]
    public async Task FinishedGame_RejectsNewRealtimeSubscriptionWhileKeepingParticipantReplayAvailable()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, _) = await SeedPlayersAsync(factory);
        var game = await CreateGameAsync(client, white.Id, black.Id);

        using (var resign = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{game.Id}/resign"))
        {
            resign.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(white.Id));
            Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(resign)).StatusCode);
        }

        await using var connection = CreateConnection(factory, CreateToken(white.Id));
        await connection.StartAsync();
        try
        {
            await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("JoinGame", game.Id));

            using var replay = new HttpRequestMessage(HttpMethod.Get, $"/api/v1/games/{game.Id}");
            replay.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(white.Id));
            var response = await client.SendAsync(replay);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("Finished", (await response.Content.ReadFromJsonAsync<GameDto>())!.Status);
        }
        finally { await connection.StopAsync(); }
    }

    [Fact]
    public async Task GameChat_IsEphemeralPrivateAndDeliveredOnlyToActiveParticipants()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, outsider) = await SeedPlayersAsync(factory);
        var game = await CreateGameAsync(client, white.Id, black.Id);
        await using var whiteConnection = CreateConnection(factory, CreateToken(white.Id));
        await using var blackConnection = CreateConnection(factory, CreateToken(black.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(outsider.Id));
        var whiteChat = ReceiveChat(whiteConnection); var blackChat = ReceiveChat(blackConnection);
        await Task.WhenAll(whiteConnection.StartAsync(), blackConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(whiteConnection.InvokeAsync("JoinGame", game.Id), blackConnection.InvokeAsync("JoinGame", game.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("SendChatMessage", game.Id, "intruso"));

            await whiteConnection.InvokeAsync("SendChatMessage", game.Id, "  Hola rival  ");
            var receivedByWhite = await ReadChatAsync(whiteChat.Reader);
            var receivedByBlack = await ReadChatAsync(blackChat.Reader);
            Assert.All(new[] { receivedByWhite, receivedByBlack }, envelope =>
            {
                Assert.Equal("game.chat", envelope.EventName);
                Assert.Equal(game.Id, envelope.Payload.GameId);
                Assert.Equal(white.Id, envelope.Payload.SenderUserId);
                Assert.Equal("Hola rival", envelope.Payload.Text);
            });
        }
        finally { await Task.WhenAll(whiteConnection.StopAsync(), blackConnection.StopAsync(), outsiderConnection.StopAsync()); }
    }

    [Fact]
    public async Task DrawOffer_IsPrivateRealtimeAndAcceptanceSettlesTheAuthoritativeDraw()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, outsider) = await SeedPlayersAsync(factory);
        var game = await CreateGameAsync(client, white.Id, black.Id);
        await MoveAsync(client, game.Id, white.Id, 0, "e2", "e4");
        await MoveAsync(client, game.Id, black.Id, 1, "e7", "e5");
        await MoveAsync(client, game.Id, white.Id, 2, "g1", "f3");
        await MoveAsync(client, game.Id, black.Id, 3, "b8", "c6");

        await using var whiteConnection = CreateConnection(factory, CreateToken(white.Id));
        await using var blackConnection = CreateConnection(factory, CreateToken(black.Id));
        await using var outsiderConnection = CreateConnection(factory, CreateToken(outsider.Id));
        var whiteEvents = ReceiveGames(whiteConnection);
        var blackEvents = ReceiveGames(blackConnection);
        var outsiderEvents = ReceiveGames(outsiderConnection);
        await Task.WhenAll(whiteConnection.StartAsync(), blackConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(whiteConnection.InvokeAsync("JoinGame", game.Id), blackConnection.InvokeAsync("JoinGame", game.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("JoinGame", game.Id));

            var offered = await DrawOfferAsync(client, game.Id, white.Id, "draw-offer");
            Assert.Equal(white.Id, offered.DrawOfferByPlayerId);
            Assert.NotNull(offered.DrawOfferCreatedAtUtc);
            await AssertDeliveryAsync(offered, await ReadEventAsync(whiteEvents.Reader), await ReadEventAsync(blackEvents.Reader));
            await Task.Delay(250);
            Assert.False(outsiderEvents.Reader.TryPeek(out _), "A third party must never receive a private draw offer.");

            var accepted = await DrawOfferAsync(client, game.Id, black.Id, "draw-offer/accept");
            Assert.Equal("Finished", accepted.Status);
            Assert.Equal("1/2-1/2", accepted.Result);
            Assert.Equal("DrawAgreement", accepted.TerminationReason);
            Assert.Null(accepted.DrawOfferByPlayerId);
            await AssertDeliveryAsync(accepted, await ReadEventAsync(whiteEvents.Reader), await ReadEventAsync(blackEvents.Reader));
        }
        finally { await Task.WhenAll(whiteConnection.StopAsync(), blackConnection.StopAsync(), outsiderConnection.StopAsync()); }
    }

    [Fact]
    public async Task GameMove_ClosesOnThreefoldRepetitionFromDurablePositionHistory()
    {
        using var factory = new PublicApiFactory();
        using var client = factory.CreateClient();
        var (white, black, _) = await SeedPlayersAsync(factory);
        var game = await CreateGameAsync(client, white.Id, black.Id);
        var sequence = new (Guid PlayerId, string From, string To)[]
        {
            (white.Id, "g1", "f3"), (black.Id, "g8", "f6"),
            (white.Id, "f3", "g1"), (black.Id, "f6", "g8"),
            (white.Id, "g1", "f3"), (black.Id, "g8", "f6"),
            (white.Id, "f3", "g1"), (black.Id, "f6", "g8")
        };

        GameDto snapshot = game;
        for (var index = 0; index < sequence.Length; index++)
        {
            var move = sequence[index];
            snapshot = await MoveAsync(client, game.Id, move.PlayerId, index, move.From, move.To);
        }

        Assert.Equal("Finished", snapshot.Status);
        Assert.Equal("1/2-1/2", snapshot.Result);
        Assert.Equal("ThreefoldRepetition", snapshot.TerminationReason);
        Assert.Equal(8, snapshot.ExpectedPly);
    }

    private static async Task<(UserAccount White, UserAccount Black, UserAccount Outsider)> SeedPlayersAsync(PublicApiFactory factory)
    {
        var now = DateTimeOffset.UtcNow;
        var white = UserAccount.Create($"white-live-{Guid.NewGuid():N}@local.test", "Blancas en vivo", now);
        var black = UserAccount.Create($"black-live-{Guid.NewGuid():N}@local.test", "Negras en vivo", now);
        var outsider = UserAccount.Create($"outsider-game-{Guid.NewGuid():N}@local.test", "Tercero en vivo", now);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(white, black, outsider);
        await db.SaveChangesAsync();
        return (white, black, outsider);
    }

    private static async Task<GameDto> CreateGameAsync(HttpClient client, Guid whiteId, Guid blackId)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/games")
        {
            Content = JsonContent.Create(new CreateGameRequest(blackId, "5+0"))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(whiteId));
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GameDto>())!;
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

    private static async Task<GameDto> DrawOfferAsync(HttpClient client, Guid gameId, Guid playerId, string suffix)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/games/{gameId}/{suffix}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken(playerId));
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GameDto>())!;
    }

    private static Channel<RealtimeEventEnvelope<GameDto>> ReceiveGames(HubConnection connection)
    {
        var messages = Channel.CreateUnbounded<RealtimeEventEnvelope<GameDto>>();
        connection.On<RealtimeEventEnvelope<GameDto>>("game.updated", message => messages.Writer.TryWrite(message));
        return messages;
    }

    private static Channel<bool> ReceiveRevocations(HubConnection connection)
    {
        var messages = Channel.CreateUnbounded<bool>();
        connection.On("game.access_revoked", () => messages.Writer.TryWrite(true));
        return messages;
    }

    private static Channel<RealtimeEventEnvelope<GameChatMessageDto>> ReceiveChat(HubConnection connection)
    {
        var messages = Channel.CreateUnbounded<RealtimeEventEnvelope<GameChatMessageDto>>();
        connection.On<RealtimeEventEnvelope<GameChatMessageDto>>("game.chat", message => messages.Writer.TryWrite(message));
        return messages;
    }

    private static async Task<RealtimeEventEnvelope<GameDto>> ReadEventAsync(ChannelReader<RealtimeEventEnvelope<GameDto>> messages) =>
        await messages.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

    private static async Task ReadRevocationAsync(ChannelReader<bool> messages) =>
        Assert.True(await messages.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)));

    private static async Task<RealtimeEventEnvelope<GameChatMessageDto>> ReadChatAsync(ChannelReader<RealtimeEventEnvelope<GameChatMessageDto>> messages) =>
        await messages.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));

    private static Task AssertDeliveryAsync(GameDto game, params RealtimeEventEnvelope<GameDto>[] deliveries)
    {
        Assert.All(deliveries, envelope =>
        {
            Assert.Equal("game.updated", envelope.EventName);
            Assert.Equal(1, envelope.Version);
            Assert.Equal($"game:{game.Id:N}:{game.Revision}", envelope.EventId);
            Assert.Equal(game.Id, envelope.Payload.Id);
            Assert.Equal(game.Revision, envelope.Payload.Revision);
            Assert.Equal(game.ExpectedPly, envelope.Payload.ExpectedPly);
        });
        return Task.CompletedTask;
    }

    private static HubConnection CreateConnection(PublicApiFactory factory, string token) => new HubConnectionBuilder()
        .WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/games"), options =>
        {
            options.AccessTokenProvider = () => Task.FromResult<string?>(token);
            options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            options.Transports = HttpTransportType.LongPolling;
        })
        .Build();

    private static string CreateToken(Guid subject, SystemRole role = SystemRole.Player)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()),
            new Claim("session_version", "0"),
            new Claim(ClaimTypes.Role, role.ToString())
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }
}
