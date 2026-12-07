using Chess.Domain.Games;

namespace Chess.Application.Games;

public interface IGameChallengeStore
{
    Task<GameChallenge?> FindByIdAsync(Guid challengeId, CancellationToken cancellationToken);
    Task<GameChallenge?> FindPendingAsync(Guid challengerUserId, Guid opponentUserId, string timeControl, string variant, DateTimeOffset now, CancellationToken cancellationToken);
    Task<GameChallenge?> FindPendingOpenAsync(Guid challengerUserId, DateTimeOffset now, CancellationToken cancellationToken);
    Task<GameChallenge?> FindPendingRematchAsync(Guid originalGameId, DateTimeOffset now, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<GameChallenge>> ListForPlayerAsync(Guid playerId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<GameChallenge>> ListAvailableOpenAsync(Guid playerId, DateTimeOffset now, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<GameChallenge>> ListForAdministrationAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<GameChallenge>> ListExpiredPendingAsync(DateTimeOffset now, CancellationToken cancellationToken);
    Task AddAsync(GameChallenge challenge, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
