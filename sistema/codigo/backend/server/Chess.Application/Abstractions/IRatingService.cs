using Chess.Contracts.V1;
using Chess.Domain.Games;

namespace Chess.Application.Abstractions;

public interface IRatingService
{
    Task ApplyCompletedGameAsync(Game game, CancellationToken cancellationToken);
    Task<IReadOnlyDictionary<Guid, GameRatingChangeDto>> GetGameRatingChangesAsync(Guid gameId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<LeaderboardEntryDto>> ListStandardLeaderboardAsync(CancellationToken cancellationToken);
    Task<IReadOnlyCollection<LeaderboardEntryDto>> ListRatingLeaderboardAsync(string typeCode, CancellationToken cancellationToken) => ListStandardLeaderboardAsync(cancellationToken);
    Task<PersonalRatingDto> GetPersonalStandardRatingAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<PersonalRatingChangeDto>> ListPersonalStandardHistoryAsync(Guid userId, CancellationToken cancellationToken);
}
