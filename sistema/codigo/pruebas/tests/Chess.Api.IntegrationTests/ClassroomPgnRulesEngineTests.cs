using Chess.Infrastructure.Games;

namespace Chess.Api.IntegrationTests;

public sealed class ClassroomPgnRulesEngineTests
{
    [Fact]
    public void Loads_headers_custom_fen_mainline_and_nested_variations()
    {
        var engine = new GeraChessRulesEngine();
        const string pgn = """
            [Event "Classroom"]
            [SetUp "1"]
            [FEN "4k3/8/8/8/8/8/4P3/4K3 w - - 0 1"]

            1. e4 (1. e3 Kf7 (1... Kd7)) Kf7 2. Kf2 *
            """;

        var loaded = engine.LoadPgn(pgn);

        Assert.Equal("4k3/8/8/8/8/8/4P3/4K3 w - - 0 1", loaded.InitialFen);
        Assert.Equal(["e4", "Kf7", "Kf2"], loaded.MainlineMoves);
        Assert.Equal(["e2e4", "e8f7", "e1f2"], loaded.MainlineCoordinateMoves);
        Assert.Equal(2, loaded.VariationCount);
        Assert.Equal("0/0/0", loaded.SelectedPath);
        Assert.Equal("e3", loaded.Nodes!.Single(node => node.Path == "1").San);
        Assert.Equal("Kd7", loaded.Nodes!.Single(node => node.Path == "1/1").San);
        Assert.True(engine.IsValidFen(loaded.FinalFen));
    }

    [Fact]
    public void Rejects_illegal_variation_without_accepting_the_mainline_only()
    {
        var engine = new GeraChessRulesEngine();

        Assert.False(engine.IsValidPgn("1. e4 (1. e5) e5 *"));
    }
}
