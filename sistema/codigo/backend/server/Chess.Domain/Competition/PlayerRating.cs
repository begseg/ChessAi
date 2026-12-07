using Chess.Domain.Common;

namespace Chess.Domain.Competition;

public sealed class PlayerRating
{
    public const int InitialRating = 1500;
    public const decimal InitialRatingDeviation = 350m;
    public const decimal InitialVolatility = .06m;
    private const int MinimumRating = 100;
    private const int MaximumRating = 3000;
    public const int StandardKFactor = 32;

    private PlayerRating() { }

    private PlayerRating(Guid userId, DateTimeOffset now)
    {
        UserId = userId;
        Rating = InitialRating;
        RatingDeviation = InitialRatingDeviation;
        Volatility = InitialVolatility;
        UpdatedAtUtc = now;
    }

    public Guid UserId { get; private set; }
    public int Rating { get; private set; }
    public decimal RatingDeviation { get; private set; }
    public decimal Volatility { get; private set; }
    public int GamesPlayed { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static PlayerRating Create(Guid userId, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new DomainException("rating.user_required", "A player is required for a rating.");
        return new PlayerRating(userId, now);
    }

    public int ApplyResult(int opponentRating, decimal score, DateTimeOffset now, decimal? opponentDeviation = null, decimal? opponentVolatility = null)
    {
        var next = CalculateNextRating(Rating, RatingDeviation, Volatility, opponentRating, opponentDeviation ?? InitialRatingDeviation, score);
        Rating = next.Rating;
        RatingDeviation = next.RatingDeviation;
        Volatility = next.Volatility;
        GamesPlayed++;
        UpdatedAtUtc = now;
        return next.Rating;
    }

    /// <summary>Glicko-2 update for one authoritative completed game.</summary>
    public static (int Rating, decimal RatingDeviation, decimal Volatility) CalculateNextRating(int rating, decimal deviation, decimal volatility, int opponentRating, decimal opponentDeviation, decimal score)
    {
        if (rating is < MinimumRating or > MaximumRating || opponentRating is < MinimumRating or > MaximumRating)
            throw new DomainException("rating.invalid_value", "Ratings must be within the supported range.");
        if (deviation is <= 0m or > InitialRatingDeviation || opponentDeviation is <= 0m or > InitialRatingDeviation || volatility is <= 0m or > 1m)
            throw new DomainException("rating.invalid_state", "Rating deviation or volatility is invalid.");
        if (score is < 0m or > 1m) throw new DomainException("rating.invalid_score", "A score must be between zero and one.");

        const double scale = 173.7178d;
        const double tau = .5d;
        var mu = (rating - 1500d) / scale;
        var phi = (double)deviation / scale;
        var opponentMu = (opponentRating - 1500d) / scale;
        var opponentPhi = (double)opponentDeviation / scale;
        var g = 1d / Math.Sqrt(1d + 3d * opponentPhi * opponentPhi / (Math.PI * Math.PI));
        var expected = 1d / (1d + Math.Exp(-g * (mu - opponentMu)));
        var variance = 1d / (g * g * expected * (1d - expected));
        var delta = variance * g * ((double)score - expected);
        var a = Math.Log((double)volatility * (double)volatility);
        static double F(double x, double deltaValue, double phiValue, double varianceValue, double aValue, double tauValue) =>
            Math.Exp(x) * (deltaValue * deltaValue - phiValue * phiValue - varianceValue - Math.Exp(x)) / (2d * Math.Pow(phiValue * phiValue + varianceValue + Math.Exp(x), 2d)) - (x - aValue) / (tauValue * tauValue);
        var A = a;
        double B;
        if (delta * delta > phi * phi + variance) B = Math.Log(delta * delta - phi * phi - variance);
        else { var k = 1d; while (F(a - k * tau, delta, phi, variance, a, tau) < 0d) k++; B = a - k * tau; }
        var fA = F(A, delta, phi, variance, a, tau);
        var fB = F(B, delta, phi, variance, a, tau);
        while (Math.Abs(B - A) > .000001d)
        {
            var C = A + (A - B) * fA / (fB - fA);
            var fC = F(C, delta, phi, variance, a, tau);
            if (fC * fB < 0d) { A = B; fA = fB; } else fA /= 2d;
            B = C; fB = fC;
        }
        var sigma = Math.Exp(A / 2d);
        var phiStar = Math.Sqrt(phi * phi + sigma * sigma);
        var nextPhi = 1d / Math.Sqrt(1d / (phiStar * phiStar) + 1d / variance);
        var nextMu = mu + nextPhi * nextPhi * g * ((double)score - expected);
        // Legacy persists the integer values produced by ChessBattle.js:
        // Math.round(Player.getRating()) and Math.round(Player.getRd()).
        return (Math.Clamp((int)Math.Round(nextMu * scale + 1500d, MidpointRounding.AwayFromZero), MinimumRating, MaximumRating),
            Math.Round((decimal)Math.Clamp(nextPhi * scale, 30d, 350d), 0, MidpointRounding.AwayFromZero),
            Math.Round(Math.Clamp((decimal)sigma, .01m, 1m), 8, MidpointRounding.AwayFromZero));
    }

    public static int CalculateNextRating(int currentRating, int opponentRating, decimal score)
    {
        if (currentRating is < MinimumRating or > MaximumRating || opponentRating is < MinimumRating or > MaximumRating)
            throw new DomainException("rating.invalid_value", "Ratings must be within the supported range.");
        if (score is < 0m or > 1m) throw new DomainException("rating.invalid_score", "A score must be between zero and one.");

        var expected = (double)CalculateExpectedScore(currentRating, opponentRating);
        var delta = (int)Math.Round(StandardKFactor * ((double)score - expected), MidpointRounding.AwayFromZero);
        return Math.Clamp(currentRating + delta, MinimumRating, MaximumRating);
    }

    public static decimal CalculateExpectedScore(int currentRating, int opponentRating)
    {
        if (currentRating is < MinimumRating or > MaximumRating || opponentRating is < MinimumRating or > MaximumRating)
            throw new DomainException("rating.invalid_value", "Ratings must be within the supported range.");
        var expected = 1d / (1d + Math.Pow(10d, (opponentRating - currentRating) / 400d));
        return Math.Round((decimal)expected, 6, MidpointRounding.AwayFromZero);
    }
}

public sealed class RatingChange
{
    private RatingChange() { }

    public Guid Id { get; private set; }
    public Guid GameId { get; private set; }
    public Guid UserId { get; private set; }
    public int PreviousRating { get; private set; }
    public int NewRating { get; private set; }
    public decimal PreviousDeviation { get; private set; }
    public decimal NewDeviation { get; private set; }
    public decimal PreviousVolatility { get; private set; }
    public decimal NewVolatility { get; private set; }
    public int OpponentPreviousRating { get; private set; }
    public decimal OpponentPreviousDeviation { get; private set; }
    public decimal ExpectedScore { get; private set; }
    public string RatingContext { get; private set; } = "standard:rapid";
    public int Delta { get; private set; }
    public string Outcome { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static RatingChange Create(Guid gameId, Guid userId, int previousRating, int newRating, decimal previousDeviation, decimal newDeviation, decimal previousVolatility, decimal newVolatility, int opponentPreviousRating, decimal opponentPreviousDeviation, decimal expectedScore, string ratingContext, string outcome, DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(), GameId = gameId, UserId = userId, PreviousRating = previousRating,
            NewRating = newRating, PreviousDeviation = previousDeviation, NewDeviation = newDeviation,
            PreviousVolatility = previousVolatility, NewVolatility = newVolatility, OpponentPreviousRating = opponentPreviousRating,
            OpponentPreviousDeviation = opponentPreviousDeviation, ExpectedScore = expectedScore, RatingContext = ratingContext,
            Delta = newRating - previousRating, Outcome = outcome, CreatedAtUtc = now
        };

    // Keeps local historical tests and callers source-compatible while new settlements persist the full snapshot.
    public static RatingChange Create(Guid gameId, Guid userId, int previousRating, int newRating, string outcome, DateTimeOffset now) =>
        Create(gameId, userId, previousRating, newRating, PlayerRating.InitialRatingDeviation, PlayerRating.InitialRatingDeviation,
            PlayerRating.InitialVolatility, PlayerRating.InitialVolatility, PlayerRating.InitialRating,
            PlayerRating.InitialRatingDeviation, PlayerRating.CalculateExpectedScore(previousRating, PlayerRating.InitialRating),
            "standard:rapid", outcome, now);
}

/// <summary>Equivalent to legacy JUGTipoPartida: one durable Glicko-2 state per player and game-speed type.</summary>
public sealed class PlayerRatingContext
{
    private PlayerRatingContext() { }

    private PlayerRatingContext(Guid userId, string typeCode, int rating, decimal deviation, decimal volatility, DateTimeOffset now)
    {
        UserId = userId;
        TypeCode = typeCode;
        Rating = rating;
        RatingDeviation = deviation;
        Volatility = volatility;
        UpdatedAtUtc = now;
    }

    public Guid UserId { get; private set; }
    public string TypeCode { get; private set; } = string.Empty;
    public int Rating { get; private set; }
    public decimal RatingDeviation { get; private set; }
    public decimal Volatility { get; private set; }
    public int GamesPlayed { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public static PlayerRatingContext Create(Guid userId, string typeCode, int rating, decimal deviation, decimal volatility, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new DomainException("rating.user_required", "A player is required for a rating.");
        if (typeCode is not ("1" or "2" or "3" or "4")) throw new DomainException("rating.invalid_type", "The rating type is invalid.");
        return new PlayerRatingContext(userId, typeCode, rating, deviation, volatility, now);
    }

    public int ApplyResult(int opponentRating, decimal opponentDeviation, decimal score, DateTimeOffset now)
    {
        var next = PlayerRating.CalculateNextRating(Rating, RatingDeviation, Volatility, opponentRating, opponentDeviation, score);
        Rating = next.Rating;
        RatingDeviation = next.RatingDeviation;
        Volatility = next.Volatility;
        GamesPlayed++;
        UpdatedAtUtc = now;
        return Rating;
    }
}

/// <summary>
/// Authoritative compatibility contract for legacy PARTipo/JUGTipoPartida rating pools.
/// The estimate is initial time plus forty increments, exactly as legacy
/// SP_ObtenerContextoEloPartida and ChessBattle use it.
/// </summary>
public static class RatingContextPolicy
{
    public const string Blitz = "1";
    public const string Rapid = "2";
    public const string Bullet = "3";
    public const string Classical = "4";

    public static string FromSeconds(int initialSeconds, int incrementSeconds)
    {
        if (initialSeconds < 0 || incrementSeconds < 0)
            throw new DomainException("rating.invalid_time_control", "The time control cannot be negative.");

        var estimatedSeconds = initialSeconds + (incrementSeconds * 40);
        return estimatedSeconds <= 179 ? Bullet
            : estimatedSeconds <= 479 ? Blitz
            : estimatedSeconds <= 1499 ? Rapid
            : Classical;
    }

    public static string FromGameTimeControl(string timeControl)
    {
        var pieces = (timeControl ?? string.Empty).Split('+', 2);
        if (pieces.Length == 0 || !int.TryParse(pieces[0], out var minutes) || minutes < 0)
            throw new DomainException("rating.invalid_time_control", "The game time control is invalid.");
        var increment = pieces.Length == 2 && int.TryParse(pieces[1], out var parsedIncrement) ? parsedIncrement : 0;
        if (increment < 0) throw new DomainException("rating.invalid_time_control", "The game time control is invalid.");
        return FromSeconds(minutes * 60, increment);
    }
}
