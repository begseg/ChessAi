using Chess.Domain.Backoffice;
using Chess.Domain.Competition;

namespace Chess.Domain.Tests.Competition;

public sealed class TournamentRoundTests
{
    [Fact]
    public void Pairing_SettlesOnlyOnce()
    {
        var pairing = TournamentPairing.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.True(pairing.Settle("1-0", DateTimeOffset.UtcNow));
        Assert.False(pairing.Settle("1-0", DateTimeOffset.UtcNow));
        Assert.Equal(1m, pairing.WhiteScore);
        Assert.Equal(0m, pairing.BlackScore);
    }

    [Fact]
    public void Participant_RecordScore_TracksWinDrawAndLoss()
    {
        var participant = TournamentParticipant.Create(Guid.NewGuid(), Guid.NewGuid());

        participant.RecordScore(1m);
        participant.RecordScore(.5m);
        participant.RecordScore(0m);

        Assert.Equal(3m, participant.Score);
        Assert.Equal(1, participant.Wins);
        Assert.Equal(1, participant.Draws);
        Assert.Equal(1, participant.Losses);
    }

    [Fact]
    public void Participant_RecordArenaResult_AppliesLegacyBaseScoreAndCappedStreakBonus()
    {
        var participant = TournamentParticipant.Create(Guid.NewGuid(), Guid.NewGuid());

        participant.RecordArenaResult(1m, minimumStreak: 2, streakIncrement: .5m, maximumStreak: 4);
        participant.RecordArenaResult(1m, minimumStreak: 2, streakIncrement: .5m, maximumStreak: 4);
        participant.RecordArenaResult(1m, minimumStreak: 2, streakIncrement: .5m, maximumStreak: 4);
        participant.RecordArenaResult(1m, minimumStreak: 2, streakIncrement: .5m, maximumStreak: 4);
        participant.RecordArenaResult(1m, minimumStreak: 2, streakIncrement: .5m, maximumStreak: 4);

        Assert.Equal(22m, participant.Score);
        Assert.Equal(5, participant.Wins);
        Assert.Equal(5, participant.Streak);

        participant.RecordArenaResult(.5m, minimumStreak: 2, streakIncrement: .5m, maximumStreak: 4);
        Assert.Equal(23m, participant.Score);
        Assert.Equal(1, participant.Draws);
        Assert.Equal(0, participant.Streak);

        participant.RecordArenaResult(0m, minimumStreak: 2, streakIncrement: .5m, maximumStreak: 4);
        Assert.Equal(23m, participant.Score);
        Assert.Equal(1, participant.Losses);
    }

    [Fact]
    public void Planner_AvoidsAPreviousOpponentWhenAlternativeExists()
    {
        var a = Guid.NewGuid(); var b = Guid.NewGuid(); var c = Guid.NewGuid(); var d = Guid.NewGuid();
        var plans = TournamentPairingPlanner.Create(
            [new(a, 2m, 1300), new(b, 2m, 1200), new(c, 1m, 1250), new(d, 1m, 1150)],
            [(a, b), (c, d)]);

        Assert.DoesNotContain(plans, plan => SamePair(plan, a, b) || SamePair(plan, c, d));
        Assert.Equal(2, plans.Count);
    }

    [Fact]
    public void Planner_AvoidsARepeatedByeAndBalancesColorsWhenHistoryAllowsIt()
    {
        var a = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var b = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var c = Guid.Parse("00000000-0000-0000-0000-000000000003");
        var plans = TournamentPairingPlanner.Create(
            [new(a, 2m, 1300), new(b, 1m, 1200), new(c, 0m, 1100)],
            [new TournamentPairingHistory(c, null), new TournamentPairingHistory(a, b)]);

        var bye = Assert.Single(plans, plan => plan.BlackUserId is null);
        Assert.Equal(b, bye.WhiteUserId);
        var game = Assert.Single(plans, plan => plan.BlackUserId is not null);
        Assert.Equal(c, game.WhiteUserId);
        Assert.Equal(a, game.BlackUserId);
    }

    [Fact]
    public void Participant_SwissBye_AwardsTwoPointsWithoutChangingGameStatistics()
    {
        var participant = TournamentParticipant.Create(Guid.NewGuid(), Guid.NewGuid());

        participant.RecordSwissBye();

        Assert.Equal(2m, participant.Score);
        Assert.Equal(0, participant.Wins);
        Assert.Equal(0, participant.Draws);
        Assert.Equal(0, participant.Losses);
        var pairing = TournamentPairing.CreateBye(Guid.NewGuid(), Guid.NewGuid(), participant.UserId, DateTimeOffset.UtcNow);
        Assert.Equal(2m, pairing.WhiteScore);
        Assert.Equal("Bye", pairing.Result);
    }

    [Fact]
    public void Participant_WithdrawnDuringARound_KeepsTheDurableResultButIsNotEligibleForAnotherBye()
    {
        var participant = TournamentParticipant.Create(Guid.NewGuid(), Guid.NewGuid());
        participant.Withdraw();

        participant.RecordScore(1m);

        Assert.Equal(2m, participant.Score);
        Assert.Equal(1, participant.Wins);
        Assert.Throws<Chess.Domain.Common.DomainException>(() => participant.RecordSwissBye());
    }

    [Fact]
    public void Planner_UsesFewestByesThenLowestScoreAndOldestPoint()
    {
        var now = DateTimeOffset.UtcNow;
        var a = Guid.Parse("00000000-0000-0000-0000-000000000011");
        var b = Guid.Parse("00000000-0000-0000-0000-000000000012");
        var c = Guid.Parse("00000000-0000-0000-0000-000000000013");
        var d = Guid.Parse("00000000-0000-0000-0000-000000000014");
        var e = Guid.Parse("00000000-0000-0000-0000-000000000015");

        var plans = TournamentPairingPlanner.Create(
            [
                new(a, 4m, 1500, LastPointAtUtc: now.AddMinutes(-2)),
                new(b, 2m, 1400, LastPointAtUtc: now.AddMinutes(-5)),
                new(c, 2m, 1300, LastPointAtUtc: now.AddMinutes(-10)),
                new(d, 0m, 1200, LastPointAtUtc: now.AddMinutes(-20)),
                new(e, 0m, 1100, LastPointAtUtc: now.AddMinutes(-30))
            ],
            [new TournamentPairingHistory(e, null, now.AddHours(-1))]);

        var bye = Assert.Single(plans, plan => plan.BlackUserId is null);
        Assert.Equal(d, bye.WhiteUserId);
    }

    [Fact]
    public void Planner_AvoidsFourthConsecutiveSameColorWhenReverseIsAvailable()
    {
        var a = Guid.Parse("00000000-0000-0000-0000-000000000021");
        var b = Guid.Parse("00000000-0000-0000-0000-000000000022");
        var opponents = Enumerable.Range(1, 6).Select(index => Guid.Parse($"00000000-0000-0000-0000-{index + 30:000000000000}")).ToArray();
        var history = new[]
        {
            new TournamentPairingHistory(a, opponents[0], DateTimeOffset.UtcNow.AddMinutes(-6)),
            new TournamentPairingHistory(a, opponents[1], DateTimeOffset.UtcNow.AddMinutes(-5)),
            new TournamentPairingHistory(a, opponents[2], DateTimeOffset.UtcNow.AddMinutes(-4)),
            new TournamentPairingHistory(opponents[3], b, DateTimeOffset.UtcNow.AddMinutes(-3)),
            new TournamentPairingHistory(opponents[4], b, DateTimeOffset.UtcNow.AddMinutes(-2)),
            new TournamentPairingHistory(opponents[5], b, DateTimeOffset.UtcNow.AddMinutes(-1))
        };

        var game = Assert.Single(TournamentPairingPlanner.Create([new(a, 2m, 1500), new(b, 2m, 1400)], history));

        Assert.Equal(b, game.WhiteUserId);
        Assert.Equal(a, game.BlackUserId);
    }

    private static bool SamePair(TournamentPairingPlan plan, Guid first, Guid second) =>
        (plan.WhiteUserId == first && plan.BlackUserId == second) || (plan.WhiteUserId == second && plan.BlackUserId == first);
}
