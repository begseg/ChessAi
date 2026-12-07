using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, Authorize, Route("api/v1/training")]
public sealed class TrainingController(ITrainingService service) : ControllerBase
{
    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpGet("puzzles")]
    public Task<IReadOnlyCollection<TrainingPuzzleDto>> Puzzles([FromQuery] Guid? topicId, [FromQuery] string? mode, [FromQuery] string? difficulty, CancellationToken ct) => service.ListPuzzlesAsync(Actor(), topicId, mode, difficulty, ct);

    [HttpGet("topics")]
    public Task<IReadOnlyCollection<TrainingTopicDto>> Topics(CancellationToken ct) => service.ListTopicsAsync(Actor(), ct);

    [HttpGet("puzzles/difficulty-counts")]
    public Task<IReadOnlyCollection<TrainingDifficultyCountDto>> PuzzleDifficultyCounts([FromQuery] Guid? topicId, CancellationToken ct) => service.GetPuzzleDifficultyCountsAsync(Actor(), topicId, ct);

    [HttpGet("progress")]
    public Task<TrainingProgressDto> Progress(CancellationToken ct) => service.GetProgressAsync(Actor(), ct);

    [HttpPost("puzzles/{puzzleId:guid}/attempts")]
    public Task<TrainingPuzzleAttemptDto> Submit(Guid puzzleId, SubmitTrainingPuzzleAttemptRequest request, CancellationToken ct) => service.SubmitAttemptAsync(puzzleId, request, Actor(), ct);

    [HttpPost("puzzles/{puzzleId:guid}/steps")]
    public Task<TrainingPuzzleStepDto> ValidateStep(Guid puzzleId, ValidateTrainingPuzzleStepRequest request, CancellationToken ct) => service.ValidatePuzzleStepAsync(puzzleId, request, Actor(), ct);

    [HttpGet("battle-rush")]
    public Task<IReadOnlyCollection<BattleRushDto>> Battles(CancellationToken ct) => service.ListBattlesAsync(Actor(), ct);

    [HttpPost("battle-rush")]
    public Task<BattleRushDto> CreateBattle(CreateBattleRushRequest request, CancellationToken ct) => service.CreateBattleAsync(request, Actor(), ct);

    [HttpPost("battle-rush/{battleId:guid}/accept")]
    public Task<BattleRushDto> AcceptBattle(Guid battleId, CancellationToken ct) => service.AcceptBattleAsync(battleId, Actor(), ct);

    [HttpPost("battle-rush/{battleId:guid}/cancel")]
    public Task<BattleRushDto> CancelBattle(Guid battleId, CancellationToken ct) => service.CancelBattleAsync(battleId, Actor(), ct);

    [HttpPost("battle-rush/{battleId:guid}/attempts")]
    public Task<BattleRushAttemptResultDto> SubmitBattleAttempt(Guid battleId, SubmitBattleRushAttemptRequest request, CancellationToken ct) => service.SubmitBattleAttemptAsync(battleId, request, Actor(), ct);

    [HttpGet("rush")]
    public Task<IReadOnlyCollection<RushDto>> Rushes(CancellationToken ct) => service.ListRushesAsync(Actor(), ct);

    [HttpGet("rush/record")]
    public Task<RushRecordDto?> RushRecord(CancellationToken ct) => service.GetRushRecordAsync(Actor(), ct);

    [HttpPost("rush")]
    public Task<RushDto> CreateRush(CreateRushRequest request, CancellationToken ct) => service.CreateRushAsync(request, Actor(), ct);

    [HttpPost("rush/{rushId:guid}/attempts")]
    public Task<RushAttemptResultDto> SubmitRushAttempt(Guid rushId, SubmitRushAttemptRequest request, CancellationToken ct) => service.SubmitRushAttemptAsync(rushId, request, Actor(), ct);
}
