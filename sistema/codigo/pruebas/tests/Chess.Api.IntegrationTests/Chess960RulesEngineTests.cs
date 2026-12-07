using Chess.Domain.Games;
using Chess.Infrastructure.Games;

namespace Chess.Api.IntegrationTests;

public sealed class Chess960RulesEngineTests
{
    [Fact]
    public void AppliesKingsideCastlingFromAFischerRandomKingSquare()
    {
        var engine = new GeraChessRulesEngine();
        const string fen = "4k3/8/8/8/8/8/8/1R1K1R2 w KQ - 0 1";

        var move = engine.ApplyMove(fen, "d1", "g1", null, GameVariants.Chess960);

        Assert.Equal("O-O", move.San);
        Assert.Equal("4k3/8/8/8/8/8/8/1R3RK1 b - - 1 1", move.FenAfter);
    }

    [Fact]
    public void RejectsCastlingThroughAnAttackedSquare()
    {
        var engine = new GeraChessRulesEngine();
        const string fen = "4r1k1/8/8/8/8/8/8/1R1K1R2 w KQ - 0 1";

        var error = Assert.Throws<Chess.Domain.Common.DomainException>(() => engine.ApplyMove(fen, "d1", "g1", null, GameVariants.Chess960));

        Assert.Equal("chess.illegal_move", error.Code);
    }
}
