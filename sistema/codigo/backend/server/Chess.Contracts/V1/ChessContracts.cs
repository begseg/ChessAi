using System.ComponentModel.DataAnnotations;

namespace Chess.Contracts.V1;

public sealed record ValidateChessMoveRequest(
    [param: Required, StringLength(100)] string Fen,
    [param: Required, RegularExpression("^[a-h][1-8]$")] string From,
    [param: Required, RegularExpression("^[a-h][1-8]$")] string To,
    [param: RegularExpression("^[qQrRbBnN]$")] string? Promotion,
    [param: StringLength(32)] string? Variant = null);

public sealed record ValidateChessMoveResponse(
    string San,
    string FenAfter,
    string PgnAfter,
    bool IsGameOver,
    string? Result,
    string? TerminationReason = null);

public sealed record AnalyzeChessPositionRequest(
    [param: Required, StringLength(100)] string Fen,
    [param: Range(1, 5)] int MaximumLines = 3);

public sealed record AnalyzeChessPositionResponse(
    string Evaluator,
    int Depth,
    int EvaluationCentipawns,
    IReadOnlyList<AnalyzeChessPositionLineResponse> Lines);

public sealed record AnalyzeChessPositionLineResponse(
    string San,
    string FenAfter,
    int EvaluationCentipawns);
