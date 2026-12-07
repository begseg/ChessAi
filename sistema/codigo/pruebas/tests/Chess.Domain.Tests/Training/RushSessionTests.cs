using Chess.Domain.Common;
using Chess.Domain.Training;

namespace Chess.Domain.Tests.Training;

public sealed class RushSessionTests
{
    [Fact]
    public void StartPersistsAReplayCommandAndRejectsAnEmptyIdentifier()
    {
        var now = DateTimeOffset.UtcNow;
        var commandId = Guid.NewGuid();

        var rush = RushSession.Start(Guid.NewGuid(), BattleRushDifficulty.Normal, BattleRushConfiguration.Create(3, 5, 2, now), now, commandId);

        Assert.Equal(commandId, rush.CommandId);
        var exception = Assert.Throws<DomainException>(() => RushSession.Start(Guid.NewGuid(), BattleRushDifficulty.Normal, BattleRushConfiguration.Create(3, 5, 2, now), now, Guid.Empty));
        Assert.Equal("rush.invalid_command", exception.Code);
    }

    [Fact]
    public void TargetAndErrorLimitFinishRushAuthoritatively()
    {
        var now = DateTimeOffset.UtcNow;
        var target = RushSession.Start(Guid.NewGuid(), BattleRushDifficulty.Normal, BattleRushConfiguration.Create(3, 1, 2, now), now);
        target.Record(true, now.AddSeconds(1));
        Assert.Equal(RushStatus.Finished, target.Status);
        Assert.Equal(1, target.CorrectAnswers);

        var errors = RushSession.Start(Guid.NewGuid(), BattleRushDifficulty.Easy, BattleRushConfiguration.Create(3, 4, 1, now), now);
        errors.Record(false, now.AddSeconds(1));
        Assert.Equal(RushStatus.Finished, errors.Status);
        Assert.Equal(1, errors.Errors);
    }

    [Fact]
    public void ExpirationFinishesRushAndRejectsFurtherAnswer()
    {
        var now = DateTimeOffset.UtcNow;
        var rush = RushSession.Start(Guid.NewGuid(), BattleRushDifficulty.Hard, BattleRushConfiguration.Create(1, 4, 2, now), now);
        var error = Assert.Throws<DomainException>(() => rush.Record(true, now.AddMinutes(1)));
        Assert.Equal("rush.expired", error.Code);
        Assert.Equal(RushStatus.Finished, rush.Status);
        Assert.False(rush.FinishIfExpired(now.AddMinutes(2)));
    }

    [Fact]
    public void SurvivalRushDoesNotExpireButStillEndsAfterItsThirdError()
    {
        var now = DateTimeOffset.UtcNow;
        var rush = RushSession.Start(Guid.NewGuid(), BattleRushDifficulty.Normal, RushMode.Survival, 3, 5, 3, now, Guid.NewGuid());

        Assert.False(rush.FinishIfExpired(now.AddDays(1)));
        rush.Record(false, now.AddDays(1));
        rush.Record(false, now.AddDays(1).AddSeconds(1));
        rush.Record(false, now.AddDays(1).AddSeconds(2));

        Assert.Equal(RushStatus.Finished, rush.Status);
        Assert.Equal(3, rush.Errors);
    }
}
