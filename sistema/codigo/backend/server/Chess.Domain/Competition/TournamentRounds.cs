using Chess.Domain.Common;

namespace Chess.Domain.Competition;

public enum TournamentRoundStatus { Active, Completed }

public sealed record TournamentPairingSeed(
    Guid UserId,
    decimal Score,
    int Rating,
    int LastRatingVariation = 0,
    DateTimeOffset? LastPointAtUtc = null,
    Guid? StableId = null);
public sealed record TournamentPairingPlan(Guid WhiteUserId, Guid? BlackUserId);
public sealed record TournamentPairingHistory(Guid WhiteUserId, Guid? BlackUserId, DateTimeOffset? CreatedAtUtc = null);
public sealed record ArenaColorHistory(Guid UserId, IReadOnlyList<bool> MostRecentWhiteFirst);
public sealed record ArenaColorPlan(Guid WhiteUserId, Guid BlackUserId);
public sealed record ArenaColorEvaluation(ArenaColorPlan Plan, int Score, int HardViolations);

public static class ArenaColorPlanner
{
    public static ArenaColorPlan? TryCreate(ArenaColorHistory first, ArenaColorHistory second, int availableLobbyPlayers)
    {
        var evaluation = Evaluate(first, second);
        if (evaluation.HardViolations > 0 && availableLobbyPlayers > 2) return null;
        return evaluation.Plan;
    }

    public static ArenaColorEvaluation Evaluate(ArenaColorHistory first, ArenaColorHistory second)
    {
        var firstWhite = Score(first.MostRecentWhiteFirst, true);
        var secondWhite = Score(second.MostRecentWhiteFirst, false);
        var firstBlack = Score(first.MostRecentWhiteFirst, false);
        var secondBlack = Score(second.MostRecentWhiteFirst, true);

        var firstAsWhiteHard = firstWhite.Hard + secondWhite.Hard;
        var secondAsWhiteHard = firstBlack.Hard + secondBlack.Hard;
        var chooseSecondAsWhite = secondAsWhiteHard < firstAsWhiteHard ||
            (secondAsWhiteHard == firstAsWhiteHard && secondBlack.Value + firstBlack.Value > firstWhite.Value + secondWhite.Value) ||
            (secondAsWhiteHard == firstAsWhiteHard && secondBlack.Value + firstBlack.Value == firstWhite.Value + secondWhite.Value && WhiteCount(second.MostRecentWhiteFirst) < WhiteCount(first.MostRecentWhiteFirst));
        var hard = chooseSecondAsWhite ? secondAsWhiteHard : firstAsWhiteHard;
        var score = chooseSecondAsWhite ? secondBlack.Value + firstBlack.Value : firstWhite.Value + secondWhite.Value;
        var plan = chooseSecondAsWhite ? new ArenaColorPlan(second.UserId, first.UserId) : new ArenaColorPlan(first.UserId, second.UserId);
        return new ArenaColorEvaluation(plan, score, hard);
    }

    private static (int Value, int Hard) Score(IReadOnlyList<bool> history, bool white)
    {
        var value = white ? history.Count(color => !color) - history.Count(color => color) : history.Count(color => color) - history.Count(color => !color);
        if (history.Count == 0) return (value, 0);
        var last = history[0];
        var streak = history.TakeWhile(color => color == last).Count();
        return last != white ? (value + 20, 0) : (value - (10 * Math.Max(1, streak)), streak >= 3 ? 1 : 0);
    }

    private static int WhiteCount(IReadOnlyList<bool> history) => history.Count(color => color);
}

public static class TournamentPairingPlanner
{
    public static IReadOnlyCollection<TournamentPairingPlan> Create(IEnumerable<TournamentPairingSeed> seeds, IEnumerable<(Guid First, Guid Second)> previousPairs)
    {
        return Create(seeds, previousPairs.Select(pair => new TournamentPairingHistory(pair.First, pair.Second)));
    }

    public static IReadOnlyCollection<TournamentPairingPlan> Create(IEnumerable<TournamentPairingSeed> seeds, IEnumerable<TournamentPairingHistory> previousPairings)
    {
        var pairings = previousPairings.OrderBy(pair => pair.CreatedAtUtc ?? DateTimeOffset.MinValue).ToArray();
        var meetings = pairings
            .Where(pair => pair.BlackUserId is not null)
            .GroupBy(pair => Key(pair.WhiteUserId, pair.BlackUserId!.Value))
            .ToDictionary(group => group.Key, group => group.Count());
        var previousByes = pairings
            .Where(pair => pair.BlackUserId is null)
            .GroupBy(pair => pair.WhiteUserId)
            .ToDictionary(group => group.Key, group => group.Count());
        var colors = new Dictionary<Guid, List<bool>>();
        foreach (var pairing in pairings.Where(pair => pair.BlackUserId is not null))
        {
            colors.GetValueOrDefault(pairing.WhiteUserId)?.Add(true);
            if (!colors.ContainsKey(pairing.WhiteUserId)) colors[pairing.WhiteUserId] = [true];
            var black = pairing.BlackUserId!.Value;
            colors.GetValueOrDefault(black)?.Add(false);
            if (!colors.ContainsKey(black)) colors[black] = [false];
        }
        var queue = seeds
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Rating)
            .ThenByDescending(item => item.LastRatingVariation)
            .ThenBy(item => item.StableId ?? item.UserId)
            .ToList();
        var seedOrder = queue.Select((seed, index) => (seed.UserId, index)).ToDictionary(item => item.UserId, item => item.index);
        var plans = new List<TournamentPairingPlan>();
        if (queue.Count % 2 == 1)
        {
            var bye = queue
                .OrderBy(item => previousByes.GetValueOrDefault(item.UserId))
                .ThenBy(item => item.Score)
                .ThenBy(item => item.LastPointAtUtc ?? DateTimeOffset.MinValue)
                .ThenBy(item => item.StableId ?? item.UserId)
                .First();
            queue.Remove(bye);
            plans.Add(new TournamentPairingPlan(bye.UserId, null));
        }
        while (queue.Count > 1)
        {
            var first = queue[0];
            queue.RemoveAt(0);
            var selected = queue
                .Select(candidate =>
                {
                    var key = Key(first.UserId, candidate.UserId);
                    var orientation = EvaluateColors(first.UserId, candidate.UserId, colors);
                    return new
                    {
                        Candidate = candidate,
                        Meetings = meetings.GetValueOrDefault(key),
                        orientation.HardViolation,
                        orientation.Cost,
                        Distance = Math.Abs(seedOrder[first.UserId] - seedOrder[candidate.UserId]),
                        Order = seedOrder[candidate.UserId],
                        orientation.FirstIsWhite
                    };
                })
                .OrderBy(item => item.Meetings == 0 ? 0 : 1)
                .ThenBy(item => item.Meetings)
                .ThenBy(item => item.HardViolation ? 1 : 0)
                .ThenBy(item => item.Cost)
                .ThenBy(item => item.Distance)
                .ThenBy(item => item.Order)
                .First();
            queue.Remove(selected.Candidate);
            plans.Add(selected.FirstIsWhite
                ? new TournamentPairingPlan(first.UserId, selected.Candidate.UserId)
                : new TournamentPairingPlan(selected.Candidate.UserId, first.UserId));
        }
        return plans;
    }

    private static (bool FirstIsWhite, int Cost, bool HardViolation) EvaluateColors(Guid first, Guid second, IReadOnlyDictionary<Guid, List<bool>> colors)
    {
        var firstHistory = colors.GetValueOrDefault(first) ?? [];
        var secondHistory = colors.GetValueOrDefault(second) ?? [];
        var firstWhiteCost = ColorCost(firstHistory, true) + ColorCost(secondHistory, false);
        var secondWhiteCost = ColorCost(firstHistory, false) + ColorCost(secondHistory, true);
        var firstIsWhite = secondWhiteCost >= firstWhiteCost;
        var cost = firstIsWhite ? firstWhiteCost : secondWhiteCost;
        return (firstIsWhite, cost, cost >= 10000);
    }

    private static int ColorCost(List<bool> history, bool nextWhite)
    {
        var whites = history.Count(color => color);
        var blacks = history.Count - whites;
        var balance = Math.Abs((whites + (nextWhite ? 1 : 0)) - (blacks + (nextWhite ? 0 : 1))) * 10;
        if (history.Count == 0) return balance;
        var last = history[^1];
        var streak = history.AsEnumerable().Reverse().TakeWhile(color => color == last).Count();
        var hard = last == nextWhite && streak >= 3 ? 10000 : 0;
        var repeatedColor = last == nextWhite ? streak : 0;
        return hard + balance + repeatedColor;
    }

    private static string Key(Guid first, Guid second) => first.CompareTo(second) < 0 ? $"{first:N}:{second:N}" : $"{second:N}:{first:N}";
}

public sealed class TournamentRound
{
    private TournamentRound() { }
    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public int Number { get; private set; }
    public TournamentRoundStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public static TournamentRound Create(Guid tournamentId, int number, DateTimeOffset now)
    {
        if (tournamentId == Guid.Empty || number < 1) throw new DomainException("tournament.invalid_round", "A tournament round is invalid.");
        return new TournamentRound { Id = Guid.NewGuid(), TournamentId = tournamentId, Number = number, Status = TournamentRoundStatus.Active, CreatedAtUtc = now };
    }

    public void Complete(DateTimeOffset now)
    {
        if (Status == TournamentRoundStatus.Completed) return;
        Status = TournamentRoundStatus.Completed;
        CompletedAtUtc = now;
    }
}

public sealed class TournamentPairing
{
    private TournamentPairing() { }
    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public Guid TournamentRoundId { get; private set; }
    public Guid WhiteUserId { get; private set; }
    public Guid? BlackUserId { get; private set; }
    public Guid? GameId { get; private set; }
    public string? Result { get; private set; }
    public decimal WhiteScore { get; private set; }
    public decimal BlackScore { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public bool IsCompleted => CompletedAtUtc is not null;

    public static TournamentPairing Create(Guid tournamentId, Guid roundId, Guid whiteUserId, Guid blackUserId, Guid gameId, DateTimeOffset now)
    {
        if (tournamentId == Guid.Empty || roundId == Guid.Empty || whiteUserId == Guid.Empty || blackUserId == Guid.Empty || gameId == Guid.Empty || whiteUserId == blackUserId)
            throw new DomainException("tournament.invalid_pairing", "A tournament pairing is invalid.");
        return new TournamentPairing { Id = Guid.NewGuid(), TournamentId = tournamentId, TournamentRoundId = roundId, WhiteUserId = whiteUserId, BlackUserId = blackUserId, GameId = gameId, CreatedAtUtc = now };
    }

    public static TournamentPairing CreateBye(Guid tournamentId, Guid roundId, Guid userId, DateTimeOffset now) =>
        new() { Id = Guid.NewGuid(), TournamentId = tournamentId, TournamentRoundId = roundId, WhiteUserId = userId, Result = "Bye", WhiteScore = 2m, BlackScore = 0m, CreatedAtUtc = now, CompletedAtUtc = now };

    public bool Settle(string result, DateTimeOffset now)
    {
        if (IsCompleted) return false;
        (WhiteScore, BlackScore) = result switch
        {
            "1-0" => (1m, 0m),
            "0-1" => (0m, 1m),
            "1/2-1/2" => (.5m, .5m),
            _ => throw new DomainException("tournament.invalid_result", "The tournament game result is invalid.")
        };
        Result = result;
        CompletedAtUtc = now;
        return true;
    }
}
