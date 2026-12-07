using Chess.Application.Games;
using Chess.Domain.Common;
using Chess.Domain.Games;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class GameStore(ChessDbContext dbContext) : IGameStore
{
    public Task<Game?> FindByIdAsync(Guid gameId, CancellationToken cancellationToken) =>
        dbContext.Games.Include(item => item.Moves)
            .SingleOrDefaultAsync(item => item.Id == gameId, cancellationToken);

    public Task<Game?> FindRematchAsync(Guid originalGameId, CancellationToken cancellationToken) =>
        dbContext.Games.Include(item => item.Moves).SingleOrDefaultAsync(item => item.RematchOfGameId == originalGameId, cancellationToken);

    public Task<Game?> FindByCreationCommandAsync(Guid playerId, Guid commandId, CancellationToken cancellationToken) =>
        dbContext.Games.Include(item => item.Moves).SingleOrDefaultAsync(item => item.WhitePlayerId == playerId && item.CreationCommandId == commandId, cancellationToken);

    public Task<bool> HasActiveGameForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Games.AsNoTracking().AnyAsync(item => item.Status == GameStatus.Active && (item.WhitePlayerId == userId || item.BlackPlayerId == userId), cancellationToken);

    public Task<bool> IsTournamentGameAsync(Guid gameId, CancellationToken cancellationToken) =>
        dbContext.TournamentPairings.AsNoTracking().AnyAsync(item => item.GameId == gameId, cancellationToken);

    public async Task<bool> ResumeTournamentClockIfPausedAsync(Guid gameId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsRelational())
        {
            var tracked = await dbContext.Games.SingleOrDefaultAsync(
                item => item.Id == gameId && item.Status == GameStatus.Active && item.Origin == "Tournament" && item.IsClockPaused,
                cancellationToken);
            if (tracked is null) return false;
            tracked.ResumeClock(now);
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }

        return await dbContext.Games
            .Where(item => item.Id == gameId && item.Status == GameStatus.Active && item.Origin == "Tournament" && item.IsClockPaused)
            .ExecuteUpdateAsync(update => update
                .SetProperty(item => item.IsClockPaused, false)
                .SetProperty(item => item.ClockPausedAtUtc, (DateTimeOffset?)null)
                .SetProperty(item => item.ClockStartedAtUtc, now)
                .SetProperty(item => item.Revision, item => item.Revision + 1), cancellationToken) == 1;
    }

    public Task<GameTournamentContext?> FindTournamentContextAsync(Guid gameId, CancellationToken cancellationToken) =>
        (from pairing in dbContext.TournamentPairings.AsNoTracking()
         join tournament in dbContext.Tournaments.AsNoTracking() on pairing.TournamentId equals tournament.Id
         where pairing.GameId == gameId
         select new GameTournamentContext(tournament.Id, tournament.Name))
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyCollection<Game>> ListByPlayerAsync(Guid playerId, CancellationToken cancellationToken) =>
        await dbContext.Games.AsNoTracking().Include(item => item.Moves)
            .Where(item => item.WhitePlayerId == playerId || item.BlackPlayerId == playerId)
            .OrderByDescending(item => item.CreatedAtUtc).Take(100).ToArrayAsync(cancellationToken);

    public async Task AddAsync(Game game, CancellationToken cancellationToken)
    {
        await dbContext.Games.AddAsync(game, cancellationToken);
        if (game.Status != GameStatus.Active) return;
        await dbContext.ActiveGameParticipants.AddRangeAsync(
            ActiveGameParticipant.Create(game.Id, game.WhitePlayerId, game.CreatedAtUtc),
            ActiveGameParticipant.Create(game.Id, game.BlackPlayerId, game.CreatedAtUtc));
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        var finishedGameIds = dbContext.ChangeTracker.Entries<Game>()
            .Where(entry => entry.State is EntityState.Modified && entry.Entity.Status != GameStatus.Active)
            .Select(entry => entry.Entity.Id)
            .Distinct()
            .ToArray();
        if (finishedGameIds.Length > 0)
        {
            var reservations = await dbContext.ActiveGameParticipants.Where(item => finishedGameIds.Contains(item.GameId)).ToArrayAsync(cancellationToken);
            // A tournament may carry a tracked reservation into the next round before this
            // save. SQL still matches the old GameId, but the tracked entity already points at
            // the next game and must not be removed.
            dbContext.ActiveGameParticipants.RemoveRange(reservations.Where(item => finishedGameIds.Contains(item.GameId)));
        }
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            throw new DomainException("game.concurrent_update", "The game changed while the command was being processed.");
        }
        catch (DbUpdateException exception) when (exception.InnerException?.Message.Contains("IX_GameMoves_CommandId", StringComparison.OrdinalIgnoreCase) == true)
        {
            dbContext.ChangeTracker.Clear();
            throw new DomainException("game.command_conflict", "The command identifier was already processed.");
        }
        catch (DbUpdateException exception) when (exception.InnerException?.Message.Contains("IX_Games_RematchOfGameId", StringComparison.OrdinalIgnoreCase) == true)
        {
            // A concurrent request persisted the sole rematch first. Drop the failed Added aggregate so
            // the caller can query and return the durable winner without trying to re-save it.
            dbContext.ChangeTracker.Clear();
            throw new DomainException("game.rematch_conflict", "A rematch for this game is already being created.");
        }
        catch (DbUpdateException exception) when (exception.InnerException?.Message.Contains("IX_Games_WhitePlayerId_CreationCommandId", StringComparison.OrdinalIgnoreCase) == true)
        {
            dbContext.ChangeTracker.Clear();
            throw new DomainException("game.creation_command_conflict", "The game creation command was already processed.");
        }
        catch (DbUpdateException exception) when (IsActiveParticipantConflict(exception))
        {
            dbContext.ChangeTracker.Clear();
            throw new DomainException("game.player_busy", "A player is already in an active game.");
        }
        catch (DbUpdateException exception) when (IsSettlementConflict(exception))
        {
            // Rating settlement is guarded by the durable rating rows. A second request may reach a
            // completed game after another scope has already settled it; discard its pending changes
            // so the caller can reload the single authoritative result without applying Elo twice.
            dbContext.ChangeTracker.Clear();
            throw new DomainException("game.settlement_conflict", "The completed game was already settled by another request.");
        }
    }

    private static bool IsSettlementConflict(DbUpdateException exception)
    {
        var message = exception.ToString();
        return message.Contains("IX_RatingChanges_GameId_UserId", StringComparison.OrdinalIgnoreCase)
            || message.Contains("PK_PlayerRatings", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsActiveParticipantConflict(DbUpdateException exception) =>
        exception.ToString().Contains("IX_ActiveGameParticipants_UserId", StringComparison.OrdinalIgnoreCase);
}
