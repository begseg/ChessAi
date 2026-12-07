using System.IdentityModel.Tokens.Jwt;
using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Threading.Channels;
using Chess.Contracts.V1;
using Chess.Domain.Identity;
using Chess.Domain.Training;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class BattleRushRealtimeTests
{
    [Fact]
    public async Task RoleInvalidation_EvictsExistingBattleMembershipAndRejectsStaleReconnect()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordTrainingRealtime: false);
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"battle-revoke-challenger-{Guid.NewGuid():N}@local.test", "Retador revocado", now);
        var opponent = UserAccount.Create($"battle-revoke-opponent-{Guid.NewGuid():N}@local.test", "Rival vigente", now);
        var administrator = UserAccount.Create($"battle-revoke-admin-{Guid.NewGuid():N}@local.test", "Admin batalla", now); administrator.AddRole(SystemRole.Administrator, now);
        var battle = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 2, 2, now), now);
        using (var setup = factory.Services.CreateScope()) { var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.AddRange(challenger, opponent, administrator); db.BattleRushes.Add(battle); await db.SaveChangesAsync(); }
        await using var challengerConnection = Connection(factory, Token(challenger.Id)); await using var opponentConnection = Connection(factory, Token(opponent.Id));
        var challengerEvents = Events(challengerConnection); var opponentEvents = Events(opponentConnection);
        await Task.WhenAll(challengerConnection.StartAsync(), opponentConnection.StartAsync());
        try
        {
            await Task.WhenAll(challengerConnection.InvokeAsync("JoinBattle", battle.Id), opponentConnection.InvokeAsync("JoinBattle", battle.Id));
            using (var update = new HttpRequestMessage(HttpMethod.Put, $"/api/v1/admin/users/{challenger.Id}/roles") { Content = JsonContent.Create(new UpdateUserRolesRequest([SystemRole.Player.ToString()])) })
            {
                update.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(administrator.Id, SystemRole.Administrator));
                Assert.True((await client.SendAsync(update)).IsSuccessStatusCode);
            }
            using (var accept = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/battle-rush/{battle.Id}/accept"))
            {
                accept.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(opponent.Id));
                Assert.True((await client.SendAsync(accept)).IsSuccessStatusCode);
            }
            Assert.Equal("Running", (await opponentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10))).Payload.Status);
            await Task.Delay(300);
            Assert.False(challengerEvents.Reader.TryPeek(out _), "A session-revoked participant must leave the private Battle Rush group before later delivery.");
            await challengerConnection.StopAsync();
            await Assert.ThrowsAsync<HttpRequestException>(() => challengerConnection.StartAsync());
        }
        finally { await Task.WhenAll(challengerConnection.StopAsync(), opponentConnection.StopAsync()); }
    }

    [Fact]
    public async Task BattleRushHub_RejectsAParticipantWhoseSessionWasRevoked()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordTrainingRealtime: false);
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"battle-revoked-challenger-{Guid.NewGuid():N}@local.test", "Retador revocado", now);
        var opponent = UserAccount.Create($"battle-revoked-opponent-{Guid.NewGuid():N}@local.test", "Rival vigente", now);
        var battle = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 2, 2, now), now);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(challenger, opponent); db.BattleRushes.Add(battle);
            await db.SaveChangesAsync();
            (await db.Users.SingleAsync(item => item.Id == challenger.Id)).InvalidateSessions(now);
            await db.SaveChangesAsync();
        }

        await using var connection = Connection(factory, Token(challenger.Id));
        await Assert.ThrowsAsync<HttpRequestException>(() => connection.StartAsync());
    }

    [Fact]
    public async Task ParticipantsReceivePersistedBattleUpdateAndOutsiderIsRejected()
    {
        using var factory = new PublicApiFactory(recordClassroomRealtime: true, recordTrainingRealtime: false);
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"battle-live-challenger-{Guid.NewGuid():N}@local.test", "Retador vivo", now);
        var opponent = UserAccount.Create($"battle-live-opponent-{Guid.NewGuid():N}@local.test", "Rival vivo", now);
        var outsider = UserAccount.Create($"battle-live-outsider-{Guid.NewGuid():N}@local.test", "Tercero vivo", now);
        var administrator = UserAccount.Create($"battle-live-admin-{Guid.NewGuid():N}@local.test", "Admin vivo", now); administrator.AddRole(SystemRole.Administrator, now);
        var battle = BattleRush.Create(challenger.Id, opponent.Id, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 2, 2, now), now);
        using (var scope = factory.Services.CreateScope()) { var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>(); db.Users.AddRange(challenger, opponent, outsider, administrator); db.BattleRushes.Add(battle); await db.SaveChangesAsync(); }
        await using var challengerConnection = Connection(factory, Token(challenger.Id)); await using var opponentConnection = Connection(factory, Token(opponent.Id)); await using var outsiderConnection = Connection(factory, Token(outsider.Id));
        var challengerEvents = Events(challengerConnection); var opponentEvents = Events(opponentConnection);
        await Task.WhenAll(challengerConnection.StartAsync(), opponentConnection.StartAsync(), outsiderConnection.StartAsync());
        try
        {
            await Task.WhenAll(challengerConnection.InvokeAsync("JoinBattle", battle.Id), opponentConnection.InvokeAsync("JoinBattle", battle.Id));
            await Assert.ThrowsAsync<HubException>(() => outsiderConnection.InvokeAsync("JoinBattle", battle.Id));
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/training/battle-rush/{battle.Id}/accept"); request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(opponent.Id));
            Assert.True((await client.SendAsync(request)).IsSuccessStatusCode);
            var first = await challengerEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)); var second = await opponentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.All(new[] { first, second }, item => { Assert.Equal("battle-rush.updated", item.EventName); Assert.Equal(1, item.Version); Assert.Equal(battle.Id, item.Payload.Id); Assert.Equal("Running", item.Payload.Status); });
            await opponentConnection.StopAsync();
            using (var snapshot = new HttpRequestMessage(HttpMethod.Get, "/api/v1/training/battle-rush")) { snapshot.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(opponent.Id)); var recovered = await snapshotResponse(client, snapshot); Assert.Contains(recovered, item => item.Id == battle.Id && item.Status == "Running"); }
            await opponentConnection.StartAsync(); await opponentConnection.InvokeAsync("JoinBattle", battle.Id);
            using var cancel = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/admin/training/battle-rush/battles/{battle.Id}/cancel"); cancel.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(administrator.Id, SystemRole.Administrator)); Assert.True((await client.SendAsync(cancel)).IsSuccessStatusCode);
            var afterRejoin = await opponentEvents.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(10)); Assert.Equal("Cancelled", afterRejoin.Payload.Status);
            await using var closedBattleConnection = Connection(factory, Token(opponent.Id));
            await closedBattleConnection.StartAsync();
            await Assert.ThrowsAsync<HubException>(() => closedBattleConnection.InvokeAsync("JoinBattle", battle.Id));
        }
        finally { await Task.WhenAll(challengerConnection.StopAsync(), opponentConnection.StopAsync(), outsiderConnection.StopAsync()); }
    }

    private static Channel<RealtimeEventEnvelope<BattleRushDto>> Events(HubConnection connection) { var channel = Channel.CreateUnbounded<RealtimeEventEnvelope<BattleRushDto>>(); connection.On<RealtimeEventEnvelope<BattleRushDto>>("battle-rush.updated", item => channel.Writer.TryWrite(item)); return channel; }
    private static async Task<BattleRushDto[]> snapshotResponse(HttpClient client, HttpRequestMessage request) { var response = await client.SendAsync(request); response.EnsureSuccessStatusCode(); return (await response.Content.ReadFromJsonAsync<BattleRushDto[]>())!; }
    private static HubConnection Connection(PublicApiFactory factory, string token) => new HubConnectionBuilder().WithUrl(new Uri(factory.Server.BaseAddress, "/hubs/battle-rush"), options => { options.AccessTokenProvider = () => Task.FromResult<string?>(token); options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler(); options.Transports = HttpTransportType.LongPolling; }).Build();
    private static string Token(Guid id, SystemRole role = SystemRole.Player, long sessionVersion = 0) { var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, id.ToString()), new Claim("session_version", sessionVersion.ToString(CultureInfo.InvariantCulture)), new Claim(ClaimTypes.Role, role.ToString()) }; var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes")); return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256))); }
}
