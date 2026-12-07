using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), Route("api/v1/admin/training/battle-rush")]
public sealed class AdminBattleRushController(ITrainingService service) : ControllerBase
{
    [HttpGet("configuration")]
    public Task<BattleRushConfigurationDto?> Configuration(CancellationToken ct) => service.GetBattleRushConfigurationAsync(ct);

    [HttpPut("configuration")]
    public Task<BattleRushConfigurationDto> SaveConfiguration(SaveBattleRushConfigurationRequest request, CancellationToken ct) => service.SaveBattleRushConfigurationAsync(request, ct);

    [HttpGet("battles")]
    public Task<IReadOnlyCollection<AdminBattleRushDto>> Battles(CancellationToken ct) => service.ListBattlesForAdministrationAsync(ct);

    [HttpPost("battles/{battleId:guid}/cancel")]
    public Task<AdminBattleRushDto> CancelBattle(Guid battleId, CancellationToken ct) => service.CancelBattleForAdministrationAsync(battleId, ct);
}
