using Chess.Domain.Competition;

namespace Chess.Domain.Tests.Competition;

public sealed class PlayerRatingTests
{
    [Fact]
    public void EqualRatings_WinAppliesStandardKFactor()
    {
        var next = PlayerRating.CalculateNextRating(1200, 1200, 1m);

        Assert.Equal(1216, next);
    }

    [Fact]
    public void ExpectedScore_IsRoundedAndExplainsTheStandardEloDelta()
    {
        var expected = PlayerRating.CalculateExpectedScore(1200, 1200);

        Assert.Equal(.5m, expected);
        Assert.Equal(16, PlayerRating.CalculateNextRating(1200, 1200, 1m) - 1200);
        Assert.Equal(-16, PlayerRating.CalculateNextRating(1200, 1200, 0m) - 1200);
    }

    [Fact]
    public void ApplyResult_UsesGlicko2AndPersistsUncertainty()
    {
        var now = DateTimeOffset.UtcNow;
        var rating = PlayerRating.Create(Guid.NewGuid(), now);

        var next = rating.ApplyResult(PlayerRating.InitialRating, 0m, now.AddMinutes(1));

        Assert.InRange(next, 100, PlayerRating.InitialRating - 1);
        Assert.InRange(rating.RatingDeviation, 30m, PlayerRating.InitialRatingDeviation);
        Assert.InRange(rating.Volatility, .000001m, 1m);
        Assert.Equal(1, rating.GamesPlayed);
        Assert.Equal(now.AddMinutes(1), rating.UpdatedAtUtc);
    }

    [Fact]
    public void Glicko2Update_ReducesDeviationAndKeepsVolatility()
    {
        var next = PlayerRating.CalculateNextRating(1200, PlayerRating.InitialRatingDeviation, PlayerRating.InitialVolatility, 1200, PlayerRating.InitialRatingDeviation, 1m);

        Assert.True(next.Rating > 1200);
        Assert.True(next.RatingDeviation < PlayerRating.InitialRatingDeviation);
        Assert.InRange(next.Volatility, .000001m, 1m);
    }

    [Fact]
    public void ContextRating_UpdatesOnlyItsOwnLegacyType()
    {
        var now = DateTimeOffset.UtcNow;
        var rapid = PlayerRatingContext.Create(Guid.NewGuid(), "2", 1500, 350m, .06m, now);

        rapid.ApplyResult(1500, 350m, 1m, now.AddMinutes(1));

        Assert.Equal("2", rapid.TypeCode);
        Assert.Equal(1, rapid.GamesPlayed);
        Assert.True(rapid.Rating > 1500);
    }

    [Theory]
    [InlineData(1500, 350, .06, 1500, 350, 1, 1662, 290, .05999968)]
    [InlineData(1500, 350, .06, 1500, 350, .5, 1500, 290, .05999896)]
    [InlineData(1500, 350, .06, 1500, 350, 0, 1338, 290, .05999968)]
    [InlineData(1720, 80, .045, 1580, 120, 1, 1731, 79, .04499943)]
    [InlineData(1720, 80, .045, 1580, 120, 0, 1697, 79, .04500108)]
    [InlineData(1350, 200, .08, 1820, 65, 1, 1546, 193, .08002127)]
    public void Glicko2Update_MatchesLegacyGoldenCorpus(
        int rating, decimal deviation, decimal volatility, int opponentRating, decimal opponentDeviation,
        decimal score, int expectedRating, decimal expectedDeviation, decimal expectedVolatility)
    {
        var actual = PlayerRating.CalculateNextRating(rating, deviation, volatility, opponentRating, opponentDeviation, score);

        Assert.Equal(expectedRating, actual.Rating);
        Assert.Equal(expectedDeviation, actual.RatingDeviation);
        Assert.Equal(expectedVolatility, actual.Volatility);
    }

    [Theory]
    [InlineData(179, 0, RatingContextPolicy.Bullet)]
    [InlineData(180, 0, RatingContextPolicy.Blitz)]
    [InlineData(479, 0, RatingContextPolicy.Blitz)]
    [InlineData(480, 0, RatingContextPolicy.Rapid)]
    [InlineData(1499, 0, RatingContextPolicy.Rapid)]
    [InlineData(1500, 0, RatingContextPolicy.Classical)]
    [InlineData(100, 2, RatingContextPolicy.Blitz)]
    public void RatingContextPolicy_MatchesLegacyBoundaries(int initialSeconds, int incrementSeconds, string expected)
    {
        Assert.Equal(expected, RatingContextPolicy.FromSeconds(initialSeconds, incrementSeconds));
    }

    [Theory]
    [InlineData("1+0", RatingContextPolicy.Bullet)]
    [InlineData("3+0", RatingContextPolicy.Blitz)]
    [InlineData("5+3", RatingContextPolicy.Blitz)]
    [InlineData("10+0", RatingContextPolicy.Rapid)]
    [InlineData("25+0", RatingContextPolicy.Classical)]
    public void GameTimeControl_UsesTheSameLegacyPool(string timeControl, string expected)
    {
        Assert.Equal(expected, RatingContextPolicy.FromGameTimeControl(timeControl));
    }
}
