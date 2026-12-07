using Chess.Application.Games;
using Chess.Domain.Common;
using Chess.Domain.Games;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class GameChallengeStore(ChessDbContext dbContext) : IGameChallengeStore
{
    public Task<GameChallenge?> FindByIdAsync(Guid challengeId, CancellationToken cancellationToken) =>
        dbContext.GameChallenges.SingleOrDefaultAsync(item => item.Id == challengeId, cancellationToken);

    public Task<GameChallenge?> FindPendingAsync(Guid challengerUserId, Guid opponentUserId, string timeControl, string variant, DateTimeOffset now, CancellationToken cancellationToken) =>
        dbContext.GameChallenges.FirstOrDefaultAsync(item => item.ChallengerUserId == challengerUserId && item.OpponentUserId == opponentUserId && item.TimeControl == timeControl && item.Variant == variant && item.Status == GameChallengeStatus.Pending && item.ExpiresAtUtc > now, cancellationToken);

    public Task<GameChallenge?> FindPendingOpenAsync(Guid challengerUserId, DateTimeOffset now, CancellationToken cancellationToken) =>
        dbContext.GameChallenges.FirstOrDefaultAsync(item => item.ChallengerUserId == challengerUserId && item.OpponentUserId == null && item.Status == GameChallengeStatus.Pending && item.ExpiresAtUtc > now, cancellationToken);

    public Task<GameChallenge?> FindPendingRematchAsync(Guid originalGameId, DateTimeOffset now, CancellationToken cancellationToken) =>
        dbContext.GameChallenges.FirstOrDefaultAsync(item => item.RematchOfGameId == originalGameId && item.Status == GameChallengeStatus.Pending && item.ExpiresAtUtc > now, cancellationToken);

    public async Task<IReadOnlyCollection<GameChallenge>> ListForPlayerAsync(Guid playerId, CancellationToken cancellationToken) =>
        await dbContext.GameChallenges.AsNoTracking().Where(item => item.ChallengerUserId == playerId || item.OpponentUserId == playerId).OrderByDescending(item => item.CreatedAtUtc).Take(100).ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<GameChallenge>> ListAvailableOpenAsync(Guid playerId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await dbContext.GameChallenges.AsNoTracking()
            .Where(item => item.OpponentUserId == null && item.ChallengerUserId != playerId && item.Status == GameChallengeStatus.Pending && item.ExpiresAtUtc > now)
            .OrderByDescending(item => item.CreatedAtUtc).Take(100).ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<GameChallenge>> ListForAdministrationAsync(CancellationToken cancellationToken) =>
        await dbContext.GameChallenges.AsNoTracking().OrderByDescending(item => item.CreatedAtUtc).Take(200).ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<GameChallenge>> ListExpiredPendingAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        await dbContext.GameChallenges.Where(item => item.Status == GameChallengeStatus.Pending && item.ExpiresAtUtc <= now).OrderBy(item => item.ExpiresAtUtc).Take(200).ToArrayAsync(cancellationToken);

    public Task AddAsync(GameChallenge challenge, CancellationToken cancellationToken) => dbContext.GameChallenges.AddAsync(challenge, cancellationToken).AsTask();

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try { await dbContext.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { dbContext.ChangeTracker.Clear(); throw new DomainException("challenge.concurrent_update", "The challenge changed while it was being processed."); }
        catch (DbUpdateException exception) when (exception.InnerException?.Message.Contains("GameChallenges", StringComparison.OrdinalIgnoreCase) == true)
        { dbContext.ChangeTracker.Clear(); throw new DomainException("challenge.duplicate", "An equivalent pending challenge already exists."); }
    }
}
