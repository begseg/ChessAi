using System.Data;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class ArenaTournamentService(ChessDbContext db, IClock clock, INotificationWriter notifications) : IArenaTournamentService
{
    private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private static readonly TimeSpan LobbyFreshness = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan HeartbeatMinimumInterval = TimeSpan.FromSeconds(2);

    public Task<ArenaTournamentStatusDto> StartAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => StartCoreAsync(tournamentId, actorUserId, cancellationToken), cancellationToken);

    private async Task<ArenaTournamentStatusDto> StartCoreAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        _ = actorUserId;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var tournament = await RequireArenaAsync(tournamentId, cancellationToken);
        if (tournament.Status == TournamentStatus.Scheduled)
        {
            if (clock.UtcNow < tournament.StartsAtUtc)
                throw new DomainException("tournament.start_not_due", "The tournament cannot start before its scheduled time.");
            if (clock.UtcNow >= tournament.EndsAtUtc)
                throw new DomainException("tournament.schedule_closed", "The tournament schedule has already ended.");
            var registeredPlayers = await db.TournamentParticipants.CountAsync(item => item.TournamentId == tournamentId, cancellationToken);
            var activePlayers = await db.TournamentParticipants.CountAsync(item => item.TournamentId == tournamentId && item.Status == PublicationStatus.Active, cancellationToken);
            if (registeredPlayers < tournament.MinimumPlayers || activePlayers < 2)
                throw new DomainException("tournament.not_enough_players", "The Arena requires its historical minimum registration and at least two active participants.");
            tournament.Start();
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (tournament.Status != TournamentStatus.Running)
        {
            throw new DomainException("tournament.cannot_start", "Only a scheduled Arena tournament can start.");
        }
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await MapStatusAsync(tournament, cancellationToken);
    }

    public Task<ArenaTournamentStatusDto> FinishAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => FinishCoreAsync(tournamentId, actorUserId, cancellationToken), cancellationToken);

    public async Task<ArenaTournamentStatusDto> GetAdministrationStatusAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        await MapStatusAsync(await RequireArenaAsync(tournamentId, cancellationToken), cancellationToken);

    private async Task<ArenaTournamentStatusDto> FinishCoreAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        _ = actorUserId;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var tournament = await RequireArenaAsync(tournamentId, cancellationToken);
        if (tournament.Status == TournamentStatus.Running)
        {
            var activeGames = await (from participant in db.TournamentParticipants
                                     join game in db.Games on participant.ActiveArenaGameId equals game.Id
                                     where participant.TournamentId == tournamentId && game.Status == GameStatus.Active
                                     select game.Id).AnyAsync(cancellationToken);
            if (activeGames) throw new DomainException("tournament.arena_games_active", "Finish the active Arena games before closing the tournament.");
            var waiting = await db.TournamentParticipants
                .Where(item => item.TournamentId == tournamentId && item.IsInArenaLobby && item.ActiveArenaGameId == null)
                .ToListAsync(cancellationToken);
            foreach (var participant in waiting) participant.LeaveArenaLobby();
            tournament.Finish();
            await db.SaveChangesAsync(cancellationToken);
        }
        else if (tournament.Status != TournamentStatus.Finished)
        {
            throw new DomainException("tournament.cannot_finish", "Only a running Arena tournament can finish.");
        }
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await MapStatusAsync(tournament, cancellationToken);
    }

    public async Task<IReadOnlyCollection<MyArenaTournamentDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken)
    {
        var rows = await (from tournament in db.Tournaments.AsNoTracking()
                          join participant in db.TournamentParticipants.AsNoTracking() on tournament.Id equals participant.TournamentId
                          where tournament.Type == "Arena" && tournament.Status == TournamentStatus.Running && participant.UserId == userId && participant.Status == PublicationStatus.Active
                          orderby tournament.EndsAtUtc
                          select new { tournament, participant }).ToListAsync(cancellationToken);
        var result = new List<MyArenaTournamentDto>(rows.Count);
        foreach (var row in rows)
        {
            var standings = await db.TournamentParticipants.AsNoTracking().Where(item => item.TournamentId == row.tournament.Id && item.Status == PublicationStatus.Active)
                .OrderByDescending(item => item.Score).ThenByDescending(item => item.Wins).ThenBy(item => item.UserId).Select(item => new { item.UserId, item.Score }).ToArrayAsync(cancellationToken);
            var rank = Array.FindIndex(standings, item => item.UserId == userId) + 1;
            result.Add(new MyArenaTournamentDto(row.tournament.Id, row.tournament.Code, row.tournament.Name, row.tournament.GameMode, row.tournament.Variant, row.tournament.InitialSeconds, row.tournament.IncrementSeconds, row.tournament.EndsAtUtc, row.tournament.Status.ToString(), row.participant.Score, rank, standings.Length, await MapLobbyAsync(row.tournament.Id, row.participant, cancellationToken)));
        }
        return result;
    }

    public Task<ArenaLobbyDto> HeartbeatAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => HeartbeatCoreAsync(tournamentId, userId, cancellationToken), cancellationToken);

    private async Task<ArenaLobbyDto> HeartbeatCoreAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var tournament = await RequireRunningArenaAsync(tournamentId, now, cancellationToken);
        var participant = await RequireActiveParticipantAsync(tournamentId, userId, cancellationToken);
        if (participant.ActiveArenaGameId is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return await MapLobbyAsync(tournament.Id, participant, cancellationToken);
        }
        if (participant.IsInArenaLobby && participant.ArenaLobbyHeartbeatAtUtc >= now - HeartbeatMinimumInterval)
        {
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return await MapLobbyAsync(tournament.Id, participant, cancellationToken);
        }

        participant.EnterArenaLobby(now);
        var freshAfter = now - LobbyFreshness;
        var available = await db.TournamentParticipants
            .Where(item => item.TournamentId == tournamentId && item.Status == PublicationStatus.Active && item.IsInArenaLobby && item.ActiveArenaGameId == null && item.ArenaLobbyHeartbeatAtUtc >= freshAfter)
            .OrderBy(item => item.ArenaLobbyHeartbeatAtUtc)
            .ThenBy(item => item.UserId)
            .ToListAsync(cancellationToken);
        var candidates = available.Where(item => item.UserId != userId).ToList();
        if (candidates.Count == 0)
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return new ArenaLobbyDto(tournamentId, "Waiting", null, null, participant.ArenaLobbyHeartbeatAtUtc);
        }

        var lastPairing = await db.TournamentPairings.AsNoTracking()
            .Where(item => item.TournamentId == tournamentId && (item.WhiteUserId == userId || item.BlackUserId == userId))
            .OrderByDescending(item => item.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        var lastOpponentId = lastPairing is null ? (Guid?)null : lastPairing.WhiteUserId == userId ? lastPairing.BlackUserId : lastPairing.WhiteUserId;
        if (candidates.Count > 1 && lastOpponentId is Guid lastOpponent && candidates.Any(item => item.UserId != lastOpponent))
            candidates = candidates.Where(item => item.UserId != lastOpponent).ToList();

        var historyUserIds = candidates.Select(item => item.UserId).Append(userId).ToArray();
        var histories = await HistoriesAsync(tournamentId, historyUserIds, cancellationToken);
        var evaluated = candidates
            .Select(item => new
            {
                Participant = item,
                Evaluation = ArenaColorPlanner.Evaluate(histories[userId], histories[item.UserId]),
                ScoreDifference = Math.Abs(item.Score - participant.Score)
            })
            .ToArray();
        var pool = evaluated.Any(item => item.Evaluation.HardViolations == 0)
            ? evaluated.Where(item => item.Evaluation.HardViolations == 0)
            : evaluated.AsEnumerable();
        var selected = pool.OrderBy(item => item.Evaluation.HardViolations)
            .ThenByDescending(item => item.Evaluation.Score)
            .ThenBy(item => item.ScoreDifference)
            .ThenBy(item => item.Participant.ArenaLobbyHeartbeatAtUtc)
            .ThenBy(item => item.Participant.UserId)
            .First();
        if (selected.Evaluation.HardViolations > 0 && available.Count > 2)
        {
            await db.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return new ArenaLobbyDto(tournamentId, "Waiting", null, null, participant.ArenaLobbyHeartbeatAtUtc);
        }
        var candidate = selected.Participant;
        var plan = selected.Evaluation.Plan;

        if (await db.ActiveGameParticipants.AnyAsync(item => item.UserId == plan.WhiteUserId || item.UserId == plan.BlackUserId, cancellationToken))
            throw new DomainException("tournament.participant_busy", "An Arena participant already has another active game.");

        var number = (await db.TournamentRounds.Where(item => item.TournamentId == tournamentId).Select(item => (int?)item.Number).MaxAsync(cancellationToken) ?? 0) + 1;
        var round = TournamentRound.Create(tournamentId, number, now);
        var variant = GameVariants.NormalizeSupported(tournament.Variant);
        var game = Game.Create(plan.WhiteUserId, plan.BlackUserId, variant, $"{Math.Max(1, (int)Math.Ceiling(tournament.InitialSeconds / 60d))}+{tournament.IncrementSeconds}", tournament.InitialSeconds * 1000L, tournament.InitialFen ?? InitialFen, now, origin: "Arena", isRated: GameVariants.IsCompetitive(variant));
        db.TournamentRounds.Add(round);
        db.Games.Add(game);
        db.ActiveGameParticipants.AddRange(
            ActiveGameParticipant.Create(game.Id, plan.WhiteUserId, now),
            ActiveGameParticipant.Create(game.Id, plan.BlackUserId, now));
        db.TournamentPairings.Add(TournamentPairing.Create(tournamentId, round.Id, plan.WhiteUserId, plan.BlackUserId, game.Id, now));
        participant.AssignArenaGame(game.Id, now);
        candidate.AssignArenaGame(game.Id, now);
        await notifications.EnqueueAsync(candidate.UserId, "tournament.arena_matched", "Rival encontrado", "Tu partida Arena está lista para jugar.", $"/jugar/partidas/{game.Id}", now, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await MapLobbyAsync(tournamentId, participant, cancellationToken);
    }

    public async Task<ArenaLobbyDto> GetLobbyAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken)
    {
        await RequireArenaAsync(tournamentId, cancellationToken);
        var participant = await RequireActiveParticipantAsync(tournamentId, userId, cancellationToken);
        return await MapLobbyAsync(tournamentId, participant, cancellationToken);
    }

    public async Task LeaveAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken)
    {
        await RequireArenaAsync(tournamentId, cancellationToken);
        var participant = await RequireActiveParticipantAsync(tournamentId, userId, cancellationToken);
        participant.LeaveArenaLobby();
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<int> ExpireEndedAsync(CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => ExpireEndedCoreAsync(cancellationToken), cancellationToken);

    private async Task<int> ExpireEndedCoreAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var expired = await db.Tournaments
            .Where(item => item.Type == "Arena" && item.Status == TournamentStatus.Running && item.EndsAtUtc <= now)
            .OrderBy(item => item.EndsAtUtc)
            .Take(100)
            .ToListAsync(cancellationToken);
        var closed = 0;
        foreach (var tournament in expired)
        {
            var hasActiveGames = await (from participant in db.TournamentParticipants.AsNoTracking()
                                        join game in db.Games.AsNoTracking() on participant.ActiveArenaGameId equals game.Id
                                        where participant.TournamentId == tournament.Id && game.Status == GameStatus.Active
                                        select game.Id).AnyAsync(cancellationToken);
            if (hasActiveGames) continue;
            var waiting = await db.TournamentParticipants.Where(item => item.TournamentId == tournament.Id && item.IsInArenaLobby && item.ActiveArenaGameId == null).ToListAsync(cancellationToken);
            foreach (var participant in waiting) participant.LeaveArenaLobby();
            tournament.Finish();
            closed++;
        }
        if (closed > 0) await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return closed;
    }

    public Task<int> ExpireInactiveLobbiesAsync(CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => ExpireInactiveLobbiesCoreAsync(cancellationToken), cancellationToken);

    private async Task<int> ExpireInactiveLobbiesCoreAsync(CancellationToken cancellationToken)
    {
        var freshAfter = clock.UtcNow - LobbyFreshness;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var stale = await (from participant in db.TournamentParticipants
                           join tournament in db.Tournaments on participant.TournamentId equals tournament.Id
                           where tournament.Type == "Arena" && tournament.Status == TournamentStatus.Running && participant.Status == PublicationStatus.Active && participant.IsInArenaLobby && participant.ActiveArenaGameId == null && participant.ArenaLobbyHeartbeatAtUtc < freshAfter
                           select participant).ToListAsync(cancellationToken);
        foreach (var participant in stale) participant.LeaveArenaLobby();
        if (stale.Count > 0) await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return stale.Count;
    }

    private async Task<Tournament> RequireArenaAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, cancellationToken)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        if (!string.Equals(tournament.Type, "Arena", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("tournament.not_arena", "This operation is only available for Arena tournaments.");
        return tournament;
    }

    private async Task<Tournament> RequireRunningArenaAsync(Guid tournamentId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var tournament = await RequireArenaAsync(tournamentId, cancellationToken);
        if (tournament.Status != TournamentStatus.Running) throw new DomainException("tournament.not_running", "The Arena tournament is not running.");
        if (now >= tournament.EndsAtUtc) throw new DomainException("tournament.arena_ended", "The Arena tournament has reached its configured end time.");
        return tournament;
    }

    private async Task<TournamentParticipant> RequireActiveParticipantAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken) =>
        await db.TournamentParticipants.SingleOrDefaultAsync(item => item.TournamentId == tournamentId && item.UserId == userId && item.Status == PublicationStatus.Active, cancellationToken)
            ?? throw new DomainException("tournament.registration_not_found", "The active tournament registration was not found.");

    private async Task<Dictionary<Guid, ArenaColorHistory>> HistoriesAsync(Guid tournamentId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken)
    {
        var pairings = await db.TournamentPairings.AsNoTracking().Where(item => item.TournamentId == tournamentId && (userIds.Contains(item.WhiteUserId) || (item.BlackUserId != null && userIds.Contains(item.BlackUserId.Value)))).OrderByDescending(item => item.CreatedAtUtc).ToListAsync(cancellationToken);
        return userIds.ToDictionary(userId => userId, userId => new ArenaColorHistory(userId, pairings.Where(item => item.WhiteUserId == userId || item.BlackUserId == userId).Select(item => item.WhiteUserId == userId).ToArray()));
    }

    private async Task<ArenaLobbyDto> MapLobbyAsync(Guid tournamentId, TournamentParticipant participant, CancellationToken cancellationToken)
    {
        if (participant.ActiveArenaGameId is not Guid gameId)
        {
            var isFresh = participant.IsInArenaLobby && participant.ArenaLobbyHeartbeatAtUtc >= clock.UtcNow - LobbyFreshness;
            return new ArenaLobbyDto(tournamentId, isFresh ? "Waiting" : "Idle", null, null, participant.ArenaLobbyHeartbeatAtUtc);
        }
        var game = await db.Games.AsNoTracking().SingleOrDefaultAsync(item => item.Id == gameId, cancellationToken);
        if (game is null || game.Status != GameStatus.Active) return new ArenaLobbyDto(tournamentId, "Idle", null, null, participant.ArenaLobbyHeartbeatAtUtc);
        var opponentId = game.WhitePlayerId == participant.UserId ? game.BlackPlayerId : game.WhitePlayerId;
        var opponent = await db.Users.AsNoTracking().Where(item => item.Id == opponentId).Select(item => item.DisplayName).SingleOrDefaultAsync(cancellationToken);
        return new ArenaLobbyDto(tournamentId, "Matched", game.Id, opponent, participant.ArenaLobbyHeartbeatAtUtc);
    }

    private async Task<ArenaTournamentStatusDto> MapStatusAsync(Tournament tournament, CancellationToken cancellationToken)
    {
        var freshAfter = clock.UtcNow - LobbyFreshness;
        var lobbyPlayers = await db.TournamentParticipants.AsNoTracking().CountAsync(item => item.TournamentId == tournament.Id && item.Status == PublicationStatus.Active && item.IsInArenaLobby && item.ActiveArenaGameId == null && item.ArenaLobbyHeartbeatAtUtc >= freshAfter, cancellationToken);
        var activeGames = await (from participant in db.TournamentParticipants.AsNoTracking()
                                 join game in db.Games.AsNoTracking() on participant.ActiveArenaGameId equals game.Id
                                 where participant.TournamentId == tournament.Id && game.Status == GameStatus.Active
                                 select game.Id).Distinct().CountAsync(cancellationToken);
        return new ArenaTournamentStatusDto(tournament.Id, tournament.Status.ToString(), tournament.StartsAtUtc, tournament.EndsAtUtc, lobbyPlayers, activeGames);
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await operation(); }
            catch (Exception exception) when (db.Database.IsSqlServer() && attempt < maximumAttempts && IsSqlDeadlock(exception))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), cancellationToken);
            }
        }
    }

    private static bool IsSqlDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is SqlException { Number: 1205 }) return true;
        return false;
    }
}
