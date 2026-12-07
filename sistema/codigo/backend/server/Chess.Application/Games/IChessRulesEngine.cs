namespace Chess.Application.Games;

public interface IChessRulesEngine
{
    bool IsValidFen(string fen);
    bool IsValidPgn(string pgn, string? initialFen = null);
    ChessPgnLoadResult LoadPgn(string pgn, string? initialFen = null);
    ChessMoveResult ApplyMove(string fen, string fromSquare, string toSquare, string? promotion, string variant = "standard");
    ChessPositionAnalysisResult AnalyzePosition(string fen, int maximumLines, CancellationToken cancellationToken = default);
}

public interface IChessAnalysisService
{
    Task<ChessPositionAnalysisResult> AnalyzeAsync(string fen, int maximumLines, CancellationToken cancellationToken);
}

public sealed record ChessMoveResult(
    string San,
    string FenAfter,
    string PgnAfter,
    bool IsGameOver,
    string? Result,
    string? TerminationReason = null);

public sealed record ChessPgnLoadResult(
    string Pgn,
    string InitialFen,
    string FinalFen,
    IReadOnlyList<string> MainlineMoves,
    int VariationCount,
    IReadOnlyList<ChessPgnNode>? Nodes = null,
    string? SelectedPath = null,
    IReadOnlyList<string>? MainlineCoordinateMoves = null);

public sealed record ChessPgnNode(string Path, string San, string Fen, int PlyIndex);

public sealed record ChessPositionAnalysisResult(
    string Evaluator,
    int Depth,
    int EvaluationCentipawns,
    IReadOnlyList<ChessAnalysisLine> Lines);

public sealed record ChessAnalysisLine(
    string San,
    string FenAfter,
    int EvaluationCentipawns);
