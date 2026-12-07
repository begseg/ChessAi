using Chess.Domain.Games;

namespace Chess.Application.Games;

public sealed record GameTournamentContext(Guid TournamentId, string TournamentName);

public interface IGameStore
{
    Task<Game?> FindByIdAsync(Guid gameId, CancellationToken cancellationToken);
    Task<Game?> FindRematchAsync(Guid originalGameId, CancellationToken cancellationToken);
    Task<Game?> FindByCreationCommandAsync(Guid playerId, Guid commandId, CancellationToken cancellationToken);
    Task<bool> HasActiveGameForUserAsync(Guid userId, CancellationToken cancellationToken);
    Task<bool> IsTournamentGameAsync(Guid gameId, CancellationToken cancellationToken);
    Task<bool> ResumeTournamentClockIfPausedAsync(Guid gameId, DateTimeOffset now, CancellationToken cancellationToken);
    Task<GameTournamentContext?> FindTournamentContextAsync(Guid gameId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Game>> ListByPlayerAsync(Guid playerId, CancellationToken cancellationToken);

    Task AddAsync(Game game, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
