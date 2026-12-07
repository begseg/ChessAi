namespace Chess.Contracts.V1;

public sealed record LeaderboardEntryDto(int Rank, Guid UserId, string DisplayName, int Rating, int GamesPlayed, DateTimeOffset UpdatedAtUtc);
public sealed record LeaderboardPageDto(IReadOnlyCollection<LeaderboardEntryDto> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public sealed record PersonalRatingDto(int Rating, int GamesPlayed, DateTimeOffset? UpdatedAtUtc, int InitialRating = 1500, int KFactor = 32);
public sealed record PersonalRatingChangeDto(Guid GameId, int PreviousRating, int NewRating, int Delta, string Outcome, DateTimeOffset CreatedAtUtc, int? OpponentPreviousRating = null, decimal? ExpectedScore = null, int KFactor = 32);
