using Chess.Domain.Common;
using Chess.Domain.Training;

namespace Chess.Domain.Tests.Training;

public sealed class BattleRushTests
{
    [Fact]
    public void LegacyDefaultsRemainAvailableAndTargetIsReducedToTheEligibleSet()
    {
        var now = DateTimeOffset.UtcNow;

        var fallback = BattleRushConfiguration.CreateForAvailableExercises(null, null, null, 12, now);
        Assert.Equal(5, fallback.DurationMinutes);
        Assert.Equal(12, fallback.TargetExercises);
        Assert.Equal(3, fallback.MaximumErrors);

        var customized = BattleRushConfiguration.CreateForAvailableExercises(8, 20, 4, 7, now);
        Assert.Equal(8, customized.DurationMinutes);
        Assert.Equal(7, customized.TargetExercises);
        Assert.Equal(4, customized.MaximumErrors);

        var exception = Assert.Throws<DomainException>(() =>
            BattleRushConfiguration.CreateForAvailableExercises(5, 30, 3, 0, now));
        Assert.Equal("battle_rush.insufficient_puzzles", exception.Code);
    }

    [Fact]
    public void RunningBattleRecordsServerSideScoresAndUsesErrorsAsTieBreak()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = Guid.NewGuid();
        var opponent = Guid.NewGuid();
        var commandId = Guid.NewGuid();
        var battle = BattleRush.Create(challenger, opponent, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 10, 3, now), now, commandId);

        Assert.Equal(commandId, battle.CommandId);
        battle.Start(opponent, now);
        battle.RecordAnswer(challenger, true, now.AddSeconds(1));
        battle.RecordAnswer(opponent, true, now.AddSeconds(1));
        battle.RecordAnswer(challenger, false, now.AddSeconds(2));
        battle.Finish(now.AddMinutes(3));

        Assert.Equal(BattleRushStatus.Finished, battle.Status);
        Assert.Equal(opponent, battle.WinnerUserId);
        Assert.Equal(1, battle.ChallengerCorrectAnswers);
        Assert.Equal(1, battle.OpponentCorrectAnswers);
        Assert.Equal(1, battle.ChallengerErrors);
        Assert.Equal(0, battle.OpponentErrors);
    }

    [Fact]
    public void ExpirationIsAuthoritativeAndPreventsFurtherAnswers()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = Guid.NewGuid();
        var opponent = Guid.NewGuid();
        var battle = BattleRush.Create(challenger, opponent, BattleRushDifficulty.Easy, BattleRushOrigin.Random, BattleRushConfiguration.Create(1, 5, 2, now), now);
        battle.Start(opponent, now);

        var exception = Assert.Throws<DomainException>(() => battle.RecordAnswer(challenger, true, now.AddMinutes(1)));

        Assert.Equal("battle_rush.expired", exception.Code);
        Assert.Equal(BattleRushStatus.Finished, battle.Status);
        Assert.False(battle.FinishIfExpired(now.AddMinutes(2)));
    }

    [Fact]
    public void RejectsInactiveConfigurationAndNonParticipants()
    {
        var now = DateTimeOffset.UtcNow;
        var configuration = BattleRushConfiguration.Create(3, 10, 3, now);
        configuration.Update(3, 10, 3, false, now);
        Assert.Throws<DomainException>(() => BattleRush.Create(Guid.NewGuid(), Guid.NewGuid(), BattleRushDifficulty.Hard, BattleRushOrigin.Friend, configuration, now));

        var active = BattleRushConfiguration.Create(3, 10, 3, now);
        var battle = BattleRush.Create(Guid.NewGuid(), Guid.NewGuid(), BattleRushDifficulty.Hard, BattleRushOrigin.Friend, active, now);
        Assert.Throws<DomainException>(() => battle.Start(Guid.NewGuid(), now));
    }

    [Fact]
    public void OnlyTheChallengedPlayerCanAcceptAndTheConfiguredTargetEndsTheBattle()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = Guid.NewGuid();
        var opponent = Guid.NewGuid();
        var battle = BattleRush.Create(challenger, opponent, BattleRushDifficulty.Easy, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 1, 2, now), now);

        var exception = Assert.Throws<DomainException>(() => battle.Start(challenger, now));
        Assert.Equal("battle_rush.acceptance_required", exception.Code);

        battle.Start(opponent, now);
        battle.RecordAnswer(challenger, true, now.AddSeconds(1));

        Assert.Equal(BattleRushStatus.Finished, battle.Status);
        Assert.Equal(challenger, battle.WinnerUserId);
    }

    [Fact]
    public void AdministrativeCancellationClosesOnlyNonTerminalBattlesAndIsIdempotent()
    {
        var now = DateTimeOffset.UtcNow;
        var challenger = Guid.NewGuid();
        var opponent = Guid.NewGuid();
        var running = BattleRush.Create(challenger, opponent, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 2, 2, now), now);
        running.Start(opponent, now);

        running.CancelAdministratively(now.AddSeconds(1));
        running.CancelAdministratively(now.AddSeconds(2));

        Assert.Equal(BattleRushStatus.Cancelled, running.Status);
        Assert.Equal(now.AddSeconds(1), running.FinishedAtUtc);

        var finished = BattleRush.Create(challenger, opponent, BattleRushDifficulty.Normal, BattleRushOrigin.Friend, BattleRushConfiguration.Create(3, 1, 2, now), now);
        finished.Start(opponent, now);
        finished.Finish(now.AddSeconds(1));
        Assert.Equal("battle_rush.cannot_cancel", Assert.Throws<DomainException>(() => finished.CancelAdministratively(now.AddSeconds(2))).Code);
    }
}
