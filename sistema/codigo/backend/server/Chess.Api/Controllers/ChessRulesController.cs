using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Games;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController]
[Route("api/v1/chess")]
public sealed class ChessRulesController(IChessRulesEngine rulesEngine, IChessAnalysisService analysisService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("validate-move")]
    [ProducesResponseType<ValidateChessMoveResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public ActionResult<ValidateChessMoveResponse> ValidateMove(ValidateChessMoveRequest request)
    {
        var result = rulesEngine.ApplyMove(request.Fen, request.From, request.To, request.Promotion, GameVariants.NormalizeSupported(request.Variant));
        return Ok(new ValidateChessMoveResponse(result.San, result.FenAfter, result.PgnAfter, result.IsGameOver, result.Result, result.TerminationReason));
    }

    // Practice analysis mirrors legacy's browser-side engine: visitors can inspect a
    // local bot game. The endpoint is still rate-limited and execution-bounded.
    [AllowAnonymous]
    [EnableRateLimiting("analysis")]
    [HttpPost("analyze")]
    [ProducesResponseType<AnalyzeChessPositionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AnalyzeChessPositionResponse>> Analyze(AnalyzeChessPositionRequest request, CancellationToken cancellationToken)
    {
        var result = await analysisService.AnalyzeAsync(request.Fen, request.MaximumLines, cancellationToken);
        return Ok(new AnalyzeChessPositionResponse(
            result.Evaluator,
            result.Depth,
            result.EvaluationCentipawns,
            result.Lines.Select(line => new AnalyzeChessPositionLineResponse(line.San, line.FenAfter, line.EvaluationCentipawns)).ToArray()));
    }
}
