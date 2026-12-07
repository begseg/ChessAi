using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class RatingService(ChessDbContext db, IClock clock) : IRatingService
{
    public async Task ApplyCompletedGameAsync(Game game, CancellationToken cancellationToken)
    {
        if (game.Status != GameStatus.Finished || string.IsNullOrWhiteSpace(game.Result) || !game.IsRated) return;
        if (!string.Equals(game.Variant, "standard", StringComparison.OrdinalIgnoreCase)) return;
        if (await db.RatingChanges.AnyAsync(item => item.GameId == game.Id, cancellationToken)) return;

        var userIds = new[] { game.WhitePlayerId, game.BlackPlayerId };
        var tournamentPace = await (from pairing in db.TournamentPairings.AsNoTracking()
                                    join tournament in db.Tournaments.AsNoTracking() on pairing.TournamentId equals tournament.Id
                                    where pairing.GameId == game.Id
                                    select new { tournament.InitialSeconds, tournament.IncrementSeconds })
            .SingleOrDefaultAsync(cancellationToken);
        var typeCode = tournamentPace is null
            ? RatingContextPolicy.FromGameTimeControl(game.TimeControl)
            : RatingContextPolicy.FromSeconds(tournamentPace.InitialSeconds, tournamentPace.IncrementSeconds);
        var contexts = await db.PlayerRatingContexts.Where(item => userIds.Contains(item.UserId) && item.TypeCode == typeCode).ToDictionaryAsync(item => item.UserId, cancellationToken);
        var baseRatings = await db.PlayerRatings.Where(item => userIds.Contains(item.UserId)).ToDictionaryAsync(item => item.UserId, cancellationToken);
        var white = GetOrCreateContext(game.WhitePlayerId, typeCode, contexts, baseRatings);
        var black = GetOrCreateContext(game.BlackPlayerId, typeCode, contexts, baseRatings);
        var (whiteScore, blackScore, whiteOutcome, blackOutcome) = GetOutcome(game.Result);
        var whiteBefore = white.Rating;
        var blackBefore = black.Rating;
        var whiteDeviationBefore = white.RatingDeviation;
        var blackDeviationBefore = black.RatingDeviation;
        var whiteVolatilityBefore = white.Volatility;
        var blackVolatilityBefore = black.Volatility;
        var now = clock.UtcNow;
        var ratingContext = $"standard:{typeCode}";
        var whiteExpected = PlayerRating.CalculateExpectedScore(whiteBefore, blackBefore);
        var blackExpected = PlayerRating.CalculateExpectedScore(blackBefore, whiteBefore);
        var whiteAfter = white.ApplyResult(blackBefore, blackDeviationBefore, whiteScore, now);
        var blackAfter = black.ApplyResult(whiteBefore, whiteDeviationBefore, blackScore, now);
        db.RatingChanges.Add(RatingChange.Create(game.Id, white.UserId, whiteBefore, whiteAfter, whiteDeviationBefore, white.RatingDeviation, whiteVolatilityBefore, white.Volatility, blackBefore, blackDeviationBefore, whiteExpected, ratingContext, whiteOutcome, now));
        db.RatingChanges.Add(RatingChange.Create(game.Id, black.UserId, blackBefore, blackAfter, blackDeviationBefore, black.RatingDeviation, blackVolatilityBefore, black.Volatility, whiteBefore, whiteDeviationBefore, blackExpected, ratingContext, blackOutcome, now));
    }

    public async Task<IReadOnlyDictionary<Guid, GameRatingChangeDto>> GetGameRatingChangesAsync(Guid gameId, CancellationToken cancellationToken) =>
        await db.RatingChanges.AsNoTracking()
            .Where(item => item.GameId == gameId)
            .ToDictionaryAsync(
                item => item.UserId,
                item => new GameRatingChangeDto(item.PreviousRating, item.NewRating, item.Delta),
                cancellationToken);

    public async Task<IReadOnlyCollection<LeaderboardEntryDto>> ListStandardLeaderboardAsync(CancellationToken cancellationToken)
        => await ListRatingLeaderboardAsync("1", cancellationToken);

    public async Task<IReadOnlyCollection<LeaderboardEntryDto>> ListRatingLeaderboardAsync(string typeCode, CancellationToken cancellationToken)
    {
        if (typeCode is not ("1" or "2" or "3" or "4")) throw new DomainException("rating.invalid_type", "The rating type is invalid.");
        var ranked = await (from rating in db.PlayerRatingContexts.AsNoTracking()
                            join user in db.Users.AsNoTracking() on rating.UserId equals user.Id
                            where user.IsActive && rating.TypeCode == typeCode
                            orderby rating.Rating descending, rating.GamesPlayed descending, rating.UserId
                            select new { rating.UserId, user.DisplayName, rating.Rating, rating.GamesPlayed, rating.UpdatedAtUtc })
            .Take(100).ToListAsync(cancellationToken);
        return ranked.Select((item, index) => new LeaderboardEntryDto(index + 1, item.UserId, item.DisplayName, item.Rating, item.GamesPlayed, item.UpdatedAtUtc)).ToArray();
    }

    public async Task<PersonalRatingDto> GetPersonalStandardRatingAsync(Guid userId, CancellationToken cancellationToken)
    {
        var rating = await db.PlayerRatingContexts.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Where(item => item.TypeCode == "1")
            .Select(item => new PersonalRatingDto(item.Rating, item.GamesPlayed, item.UpdatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken);
        return rating ?? new PersonalRatingDto(PlayerRating.InitialRating, 0, null);
    }

    public async Task<IReadOnlyCollection<PersonalRatingChangeDto>> ListPersonalStandardHistoryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var history = await db.RatingChanges.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Where(item => item.RatingContext == "standard:1")
            .OrderByDescending(item => item.CreatedAtUtc)
            .ThenByDescending(item => item.Id)
            .Take(25)
            .ToArrayAsync(cancellationToken);
        if (history.Length == 0) return [];
        var gameIds = history.Select(item => item.GameId).ToArray();
        var opponents = await db.RatingChanges.AsNoTracking()
            .Where(item => gameIds.Contains(item.GameId) && item.UserId != userId)
            .GroupBy(item => item.GameId)
            .Select(group => new { GameId = group.Key, PreviousRating = group.Single().PreviousRating })
            .ToDictionaryAsync(item => item.GameId, item => item.PreviousRating, cancellationToken);
        return history.Select(item => opponents.TryGetValue(item.GameId, out var opponentRating)
            ? new PersonalRatingChangeDto(item.GameId, item.PreviousRating, item.NewRating, item.Delta, item.Outcome, item.CreatedAtUtc, opponentRating, item.ExpectedScore, PlayerRating.StandardKFactor)
            : new PersonalRatingChangeDto(item.GameId, item.PreviousRating, item.NewRating, item.Delta, item.Outcome, item.CreatedAtUtc, null, item.ExpectedScore, PlayerRating.StandardKFactor)).ToArray();
    }

    private PlayerRatingContext GetOrCreateContext(Guid userId, string typeCode, Dictionary<Guid, PlayerRatingContext> contexts, Dictionary<Guid, PlayerRating> baseRatings)
    {
        if (contexts.TryGetValue(userId, out var existing)) return existing;
        var source = baseRatings.GetValueOrDefault(userId);
        var created = PlayerRatingContext.Create(userId, typeCode, source?.Rating ?? PlayerRating.InitialRating, source?.RatingDeviation ?? PlayerRating.InitialRatingDeviation, source?.Volatility ?? PlayerRating.InitialVolatility, clock.UtcNow);
        db.PlayerRatingContexts.Add(created);
        contexts[userId] = created;
        return created;
    }

    private static (decimal WhiteScore, decimal BlackScore, string WhiteOutcome, string BlackOutcome) GetOutcome(string result) => result switch
    {
        "1-0" => (1m, 0m, "Win", "Loss"),
        "0-1" => (0m, 1m, "Loss", "Win"),
        "1/2-1/2" => (.5m, .5m, "Draw", "Draw"),
        _ => throw new DomainException("rating.unsupported_result", "Only standard completed-game results can update the rating.")
    };

}
