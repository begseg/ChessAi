using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Chess.Api.IntegrationTests;

public sealed class TournamentOperationalReadinessTests
{
    [Fact]
    public async Task Readiness_IsRestrictedAndReportsActionableTournamentAlertsWithoutIdentifiers()
    {
        using var factory = new PublicApiFactory();
        using var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("/api/v1/admin/operations/tournaments/readiness")).StatusCode);

        var architect = UserAccount.Create($"tor-tst-architect-{Guid.NewGuid():N}@local.test", "Arquitecta TOR-TST", DateTimeOffset.UtcNow);
        architect.AddRole(SystemRole.Architect, DateTimeOffset.UtcNow);
        await SeedAlertStatesAsync(factory, architect);

        using var authorized = factory.CreateClient();
        authorized.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token(architect.Id, SystemRole.Architect));
        var response = await authorized.GetAsync("/api/v1/admin/operations/tournaments/readiness");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var readiness = await response.Content.ReadFromJsonAsync<TournamentOperationalReadinessDto>();
        Assert.NotNull(readiness);
        Assert.Equal("Critical", readiness!.Status);
        Assert.Equal(1, readiness.StaleArenaLobbies);
        Assert.Equal(1, readiness.OrphanedArenaGameReferences);
        Assert.Equal(1, readiness.RunningSwissWithoutActiveRound);
        Assert.Equal(1, readiness.ActiveRoundsWithoutOpenPairings);
        Assert.Equal(4, readiness.Alerts.Count);
        Assert.All(readiness.Alerts, alert =>
        {
            Assert.False(string.IsNullOrWhiteSpace(alert.Code));
            Assert.False(string.IsNullOrWhiteSpace(alert.RecoveryAction));
            Assert.DoesNotContain("@local.test", alert.RecoveryAction, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task PublicTournamentReadLoad_IsConsistentAndVisibleInBoundedOperationalMetrics()
    {
        using var factory = new PublicApiFactory();
        var now = DateTimeOffset.UtcNow;
        var architect = UserAccount.Create($"tor-load-architect-{Guid.NewGuid():N}@local.test", "Arquitecta carga", now);
        architect.AddRole(SystemRole.Architect, now);
        var tournament = Tournament.Create($"TOR-LOAD-{Guid.NewGuid():N}", "Carga TOR-TST", now.AddMinutes(5), now.AddHours(2), "Swiss", "Blitz", "Standard", 300, 0, 3, 0, 3000, 2, 256, "Public", minimumGames: 0);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.Add(architect);
            db.Tournaments.Add(tournament);
            await db.SaveChangesAsync();
        }

        using var client = factory.CreateClient();
        var responses = await Task.WhenAll(Enumerable.Range(0, 150).Select(_ => client.GetAsync($"/api/v1/public/tournaments/{tournament.Id}")));
        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        foreach (var response in responses) response.Dispose();

        using var metricsRequest = new HttpRequestMessage(HttpMethod.Get, "/api/v1/admin/operations/metrics");
        metricsRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token(architect.Id, SystemRole.Architect));
        var metricsResponse = await client.SendAsync(metricsRequest);
        Assert.Equal(HttpStatusCode.OK, metricsResponse.StatusCode);
        var metrics = await metricsResponse.Content.ReadFromJsonAsync<AdminOperationalMetricsDto>();
        var bucket = Assert.Single(metrics!.Buckets, item => item.Method == "GET" && item.Route == "api/v1/public/tournaments/{tournamentId:guid}" && item.StatusCode == 200);
        Assert.True(bucket.Count >= 150);
        Assert.Equal(0, bucket.ServerErrors);
        Assert.DoesNotContain(tournament.Id.ToString(), bucket.Route, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TournamentState_IsRecoveredFromPersistenceAcrossIndependentScopes()
    {
        using var factory = new PublicApiFactory();
        var now = DateTimeOffset.UtcNow;
        var tournament = Tournament.Create($"TOR-REC-{Guid.NewGuid():N}", "Recuperación TOR-TST", now.AddMinutes(-5), now.AddHours(1), "Swiss", "Blitz", "Standard", 300, 0, 2, 0, 3000, 2, 8, "Public", minimumGames: 0);
        tournament.Start();
        using (var writeScope = factory.Services.CreateScope())
        {
            var db = writeScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Tournaments.Add(tournament);
            await db.SaveChangesAsync();
        }

        using (var recoveryScope = factory.Services.CreateScope())
        {
            var recovered = await recoveryScope.ServiceProvider.GetRequiredService<ChessDbContext>().Tournaments.AsNoTracking().SingleAsync(item => item.Id == tournament.Id);
            Assert.Equal(TournamentStatus.Running, recovered.Status);
        }

        using var diagnosisScope = factory.Services.CreateScope();
        var readiness = await diagnosisScope.ServiceProvider.GetRequiredService<ITournamentOperationalReadinessService>().GetAsync(CancellationToken.None);
        Assert.Contains(readiness.Alerts, item => item.Code == "tournament.swiss_round_missing" && item.Count >= 1);
    }

    [Fact]
    public async Task ScheduledDispatcher_StartsDueSwissAndArenaButNeverStartsBeforeTheirConfiguredTime()
    {
        using var factory = new PublicApiFactory();
        var now = DateTimeOffset.UtcNow;
        var playerA = UserAccount.Create($"tor-schedule-a-{Guid.NewGuid():N}@local.test", "Programado A", now);
        var playerB = UserAccount.Create($"tor-schedule-b-{Guid.NewGuid():N}@local.test", "Programado B", now);
        var dueSwiss = Tournament.Create($"AUTO-SWISS-{Guid.NewGuid():N}", "Swiss automático", now.AddMinutes(-1), now.AddHours(1), "Swiss", "Blitz", "Standard", 300, 0, 1, 0, 3000, 2, 8, "Public", minimumGames: 0);
        var dueArena = Tournament.Create($"AUTO-ARENA-{Guid.NewGuid():N}", "Arena automática", now.AddMinutes(-1), now.AddHours(1), "Arena", "Blitz", "Standard", 300, 0, 1, 0, 3000, 2, 8, "Public", minimumGames: 0);
        var futureSwiss = Tournament.Create($"FUTURE-{Guid.NewGuid():N}", "Swiss futuro", now.AddHours(1), now.AddHours(2), "Swiss", "Blitz", "Standard", 300, 0, 1, 0, 3000, 2, 8, "Public", minimumGames: 0);

        using (var seedScope = factory.Services.CreateScope())
        {
            var db = seedScope.ServiceProvider.GetRequiredService<ChessDbContext>();
            db.Users.AddRange(playerA, playerB);
            db.Tournaments.AddRange(dueSwiss, dueArena, futureSwiss);
            foreach (var tournament in new[] { dueSwiss, dueArena, futureSwiss })
            {
                db.TournamentParticipants.Add(TournamentParticipant.Create(tournament.Id, playerA.Id));
                db.TournamentParticipants.Add(TournamentParticipant.Create(tournament.Id, playerB.Id));
            }
            await db.SaveChangesAsync();
        }

        using (var dispatchScope = factory.Services.CreateScope())
        {
            var started = await dispatchScope.ServiceProvider.GetRequiredService<ITournamentSchedulingService>().StartDueAsync(CancellationToken.None);
            Assert.Equal(2, started);
        }

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<ChessDbContext>();
        Assert.Equal(TournamentStatus.Running, (await verificationDb.Tournaments.SingleAsync(item => item.Id == dueSwiss.Id)).Status);
        Assert.Equal(TournamentStatus.Running, (await verificationDb.Tournaments.SingleAsync(item => item.Id == dueArena.Id)).Status);
        Assert.Equal(TournamentStatus.Scheduled, (await verificationDb.Tournaments.SingleAsync(item => item.Id == futureSwiss.Id)).Status);
        Assert.Single(await verificationDb.TournamentRounds.Where(item => item.TournamentId == dueSwiss.Id).ToArrayAsync());
        Assert.Empty(await verificationDb.TournamentRounds.Where(item => item.TournamentId == dueArena.Id).ToArrayAsync());

        var exception = await Assert.ThrowsAsync<Chess.Domain.Common.DomainException>(() =>
            verificationScope.ServiceProvider.GetRequiredService<ITournamentOperationsService>().StartAsync(futureSwiss.Id, Guid.Empty, CancellationToken.None));
        Assert.Equal("tournament.start_not_due", exception.Code);
    }

    private static async Task SeedAlertStatesAsync(PublicApiFactory factory, UserAccount architect)
    {
        var now = DateTimeOffset.UtcNow;
        var playerA = UserAccount.Create($"tor-alert-a-{Guid.NewGuid():N}@local.test", "Jugador A", now);
        var playerB = UserAccount.Create($"tor-alert-b-{Guid.NewGuid():N}@local.test", "Jugador B", now);

        var missingRound = Tournament.Create($"MISS-{Guid.NewGuid():N}", "Swiss sin ronda", now.AddMinutes(-10), now.AddHours(1), "Swiss", "Blitz", "Standard", 300, 0, 2, 0, 3000, 2, 8, "Public", minimumGames: 0);
        missingRound.Start();

        var completedRoundTournament = Tournament.Create($"ROUND-{Guid.NewGuid():N}", "Ronda pendiente", now.AddMinutes(-10), now.AddHours(1), "Swiss", "Blitz", "Standard", 300, 0, 2, 0, 3000, 2, 8, "Public", minimumGames: 0);
        completedRoundTournament.Start();
        var activeRound = TournamentRound.Create(completedRoundTournament.Id, 1, now.AddMinutes(-5));
        var completedBye = TournamentPairing.CreateBye(completedRoundTournament.Id, activeRound.Id, playerA.Id, now.AddMinutes(-5));

        var arena = Tournament.Create($"ARENA-{Guid.NewGuid():N}", "Arena diagnóstico", now.AddMinutes(-10), now.AddHours(1), "Arena", "Blitz", "Standard", 300, 0, 2, 0, 3000, 2, 8, "Public", minimumGames: 0);
        arena.Start();
        var stale = TournamentParticipant.Create(arena.Id, playerA.Id);
        stale.EnterArenaLobby(now.AddMinutes(-2));
        var finishedGame = Game.Create(playerA.Id, playerB.Id, "standard", "5+0", 300_000, "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", now.AddMinutes(-2));
        var orphaned = TournamentParticipant.Create(arena.Id, playerB.Id);
        orphaned.EnterArenaLobby(now.AddMinutes(-2));
        orphaned.AssignArenaGame(finishedGame.Id, now.AddMinutes(-2));
        finishedGame.Resign(playerB.Id, now.AddMinutes(-1));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        db.Users.AddRange(architect, playerA, playerB);
        db.Tournaments.AddRange(missingRound, completedRoundTournament, arena);
        db.TournamentRounds.Add(activeRound);
        db.TournamentPairings.Add(completedBye);
        db.TournamentParticipants.AddRange(stale, orphaned);
        db.Games.Add(finishedGame);
        await db.SaveChangesAsync();
    }

    private static string Token(Guid subject, SystemRole role)
    {
        var claims = new[] { new Claim(JwtRegisteredClaimNames.Sub, subject.ToString()), new Claim("session_version", "0"), new Claim(ClaimTypes.Role, role.ToString()) };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("integration-test-signing-key-with-at-least-32-bytes"));
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken("ChessModern", "ChessModern.Web", claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)));
    }
}
