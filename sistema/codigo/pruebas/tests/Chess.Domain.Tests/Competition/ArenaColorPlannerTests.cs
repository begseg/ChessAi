using Chess.Domain.Competition;

namespace Chess.Domain.Tests.Competition;

public sealed class ArenaColorPlannerTests
{
    [Fact]
    public void ChoosesColorsThatBreakTheCurrentSameColorStreaks()
    {
        var first = new ArenaColorHistory(Guid.NewGuid(), [true, true]);
        var second = new ArenaColorHistory(Guid.NewGuid(), [false, false]);

        var plan = ArenaColorPlanner.TryCreate(first, second, availableLobbyPlayers: 2);

        Assert.NotNull(plan);
        Assert.Equal(second.UserId, plan!.WhiteUserId);
        Assert.Equal(first.UserId, plan.BlackUserId);
    }

    [Fact]
    public void DoesNotForceAFourthSameColorWhenOtherLobbyPlayersAreAvailable()
    {
        var first = new ArenaColorHistory(Guid.NewGuid(), [true, true, true]);
        var second = new ArenaColorHistory(Guid.NewGuid(), [true, true, true]);

        Assert.Null(ArenaColorPlanner.TryCreate(first, second, availableLobbyPlayers: 4));
    }

    [Fact]
    public void AllowsTheOnlyAvailablePairEvenWhenColorBalanceCannotBePerfect()
    {
        var first = new ArenaColorHistory(Guid.NewGuid(), [true, true, true]);
        var second = new ArenaColorHistory(Guid.NewGuid(), [true, true, true]);

        Assert.NotNull(ArenaColorPlanner.TryCreate(first, second, availableLobbyPlayers: 2));
    }

    [Fact]
    public void BalancesHistoricalColorTotalsWhenCurrentStreaksAreEqual()
    {
        var first = new ArenaColorHistory(Guid.NewGuid(), [true, false, true]);
        var second = new ArenaColorHistory(Guid.NewGuid(), [false, true, false]);

        var plan = ArenaColorPlanner.TryCreate(first, second, availableLobbyPlayers: 2);

        Assert.NotNull(plan);
        Assert.Equal(second.UserId, plan!.WhiteUserId);
        Assert.Equal(first.UserId, plan.BlackUserId);
    }
}
