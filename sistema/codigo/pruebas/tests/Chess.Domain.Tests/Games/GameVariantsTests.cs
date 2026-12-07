using Chess.Domain.Games;

namespace Chess.Domain.Tests.Games;

public sealed class GameVariantsTests
{
    [Theory]
    [InlineData("8/8/8/3K4/8/8/8/7k w - - 0 1", 'w')]
    [InlineData("8/8/8/8/4k3/8/8/7K b - - 0 1", 'b')]
    public void KingOfTheHillRecognizesOnlyAkingInTheCentralFourSquares(string fen, char expectedWinner)
    {
        Assert.True(GameVariants.TryGetKingOfTheHillWinner(GameVariants.KingOfTheHill, fen, out var winner));
        Assert.Equal(expectedWinner, winner);
    }

    [Fact]
    public void KingOfTheHillDoesNotEndForAkingOutsideTheCentralFourSquaresOrAnotherVariant()
    {
        const string outerKing = "8/8/3K4/8/8/8/8/7k w - - 0 1";

        Assert.False(GameVariants.TryGetKingOfTheHillWinner(GameVariants.KingOfTheHill, outerKing, out _));
        Assert.False(GameVariants.TryGetKingOfTheHillWinner(GameVariants.Standard, "8/8/8/3K4/8/8/8/7k w - - 0 1", out _));
    }
}
