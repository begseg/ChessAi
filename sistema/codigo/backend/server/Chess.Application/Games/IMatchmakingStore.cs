using Chess.Domain.Games;

namespace Chess.Application.Games;

public sealed record MatchmakingJoinResult(GameMatchmakingTicket Ticket, Game? Game);

public interface IMatchmakingStore
{
    Task<MatchmakingJoinResult> JoinOrMatchAsync(Guid userId, string timeControl, string variant, long initialTimeMs, int? minimumRatingDelta, int? maximumRatingDelta, DateTimeOffset now, CancellationToken cancellationToken);
    Task<GameMatchmakingTicket?> FindLatestForUserAsync(Guid userId, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
