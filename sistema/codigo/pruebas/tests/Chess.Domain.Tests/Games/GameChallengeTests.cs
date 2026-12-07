using Chess.Domain.Common;
using Chess.Domain.Games;

namespace Chess.Domain.Tests.Games;

public sealed class GameChallengeTests
{
    [Fact]
    public void Accept_OnlyAllowsTheInvitedOpponentAndCreatesOneGameLink()
    {
        var challenger = Guid.NewGuid();
        var opponent = Guid.NewGuid();
        var challenge = GameChallenge.Create(challenger, opponent, "10+0", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(30));

        Assert.Throws<DomainException>(() => challenge.Accept(challenger, Guid.NewGuid(), DateTimeOffset.UtcNow));
        var gameId = Guid.NewGuid();
        challenge.Accept(opponent, gameId, DateTimeOffset.UtcNow);

        Assert.Equal(GameChallengeStatus.Accepted, challenge.Status);
        Assert.Equal(gameId, challenge.GameId);
    }

    [Fact]
    public void Cancel_OnlyAllowsTheChallengerWhilePending()
    {
        var challenger = Guid.NewGuid();
        var challenge = GameChallenge.Create(challenger, Guid.NewGuid(), "5+3", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(30));

        challenge.Cancel(challenger, DateTimeOffset.UtcNow);

        Assert.Equal(GameChallengeStatus.Cancelled, challenge.Status);
    }

    [Fact]
    public void Cancel_AllowsTheChallengerToRetryWithoutChangingItsTerminalState()
    {
        var challenger = Guid.NewGuid();
        var challenge = GameChallenge.Create(challenger, Guid.NewGuid(), "5+3", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(30));

        challenge.Cancel(challenger, DateTimeOffset.UtcNow);
        challenge.Cancel(challenger, DateTimeOffset.UtcNow.AddSeconds(1));

        Assert.Equal(GameChallengeStatus.Cancelled, challenge.Status);
    }

    [Fact]
    public void CancelAdministratively_PreservesTheChallengeAndIsIdempotent()
    {
        var now = DateTimeOffset.UtcNow;
        var challenge = GameChallenge.Create(Guid.NewGuid(), Guid.NewGuid(), "5+3", now, now.AddMinutes(30));

        challenge.CancelAdministratively(now);
        challenge.CancelAdministratively(now.AddSeconds(1));

        Assert.Equal(GameChallengeStatus.Cancelled, challenge.Status);
        Assert.Equal(now, challenge.RespondedAtUtc);
    }

    [Fact]
    public void CancelAdministratively_RequiresAndPreservesOperatorReason()
    {
        var now = DateTimeOffset.UtcNow;
        var administrator = Guid.NewGuid();
        var challenge = GameChallenge.Create(Guid.NewGuid(), Guid.NewGuid(), "5+3", now, now.AddMinutes(30));

        Assert.Throws<DomainException>(() => challenge.CancelAdministratively(administrator, "x", now));
        challenge.CancelAdministratively(administrator, "Conducta antideportiva reportada.", now);

        Assert.Equal(GameChallengeStatus.Cancelled, challenge.Status);
        Assert.Equal(administrator, challenge.AdministrativelyCancelledByUserId);
        Assert.Equal("Conducta antideportiva reportada.", challenge.AdministrativeCancellationReason);
    }

    [Fact]
    public void ExpiredChallenge_CannotBeAcceptedAndTransitionsToExpired()
    {
        var opponent = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var challenge = GameChallenge.Create(Guid.NewGuid(), opponent, "10+0", now, now.AddMinutes(1));

        Assert.Throws<DomainException>(() => challenge.Accept(opponent, Guid.NewGuid(), now.AddMinutes(2)));

        Assert.Equal(GameChallengeStatus.Expired, challenge.Status);
    }

    [Fact]
    public void Handicap_AllowsTheUntouchedStandardBoardLikeTheLegacyPositionEditor()
    {
        var challenge = GameChallenge.Create(Guid.NewGuid(), Guid.NewGuid(), "10+0", GameVariants.Handicap, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(30));

        Assert.Equal(GameVariants.Handicap, challenge.Variant);
        Assert.Null(challenge.InitialFen);
    }

    [Fact]
    public void OpenChallenge_IsClaimedByAnotherPlayerWhenAccepted()
    {
        var challenger = Guid.NewGuid();
        var opponent = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var challenge = GameChallenge.CreateOpen(challenger, "3+2", GameVariants.Standard, 1200, 1800, now, now.AddMinutes(30));

        Assert.True(challenge.IsOpen);
        Assert.Throws<DomainException>(() => challenge.Accept(challenger, Guid.NewGuid(), now));
        var gameId = Guid.NewGuid();
        challenge.Accept(opponent, gameId, now);

        Assert.False(challenge.IsOpen);
        Assert.Equal(opponent, challenge.OpponentUserId);
        Assert.Equal(GameChallengeStatus.Accepted, challenge.Status);
        Assert.Equal(gameId, challenge.GameId);
    }

    [Fact]
    public void OpenChallenge_RejectsAnInvertedRatingRange()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.Throws<DomainException>(() => GameChallenge.CreateOpen(Guid.NewGuid(), "10+0", GameVariants.Standard, 1800, 1200, now, now.AddMinutes(30)));
    }
}
