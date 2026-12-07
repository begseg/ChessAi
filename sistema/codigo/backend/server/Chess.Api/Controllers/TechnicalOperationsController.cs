using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Chess.Api.Controllers;

/// <summary>Read-only technical observability for the Architect role.</summary>
[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.TechnicalOperations)]
[Route("api/v1/admin/operations")]
public sealed class TechnicalOperationsController(IRecoveryReadinessService recoveryReadiness, ITournamentOperationalReadinessService tournamentReadiness, RequestMetrics requestMetrics, HealthCheckService healthChecks) : ControllerBase
{
    [HttpGet("metrics")]
    public ActionResult<AdminOperationalMetricsDto> Metrics() => Ok(requestMetrics.Snapshot());

    [HttpGet("health")]
    public async Task<ActionResult<AdminHealthStatusDto>> Health(CancellationToken ct)
    {
        var report = await healthChecks.CheckHealthAsync(ct);
        return Ok(new AdminHealthStatusDto(
            report.Status.ToString(),
            report.Entries.OrderBy(item => item.Key, StringComparer.Ordinal)
                .Select((item, index) => new AdminHealthCheckItemDto($"check-{index + 1}", item.Value.Status.ToString(), "Estado disponible para diagnóstico interno."))
                .ToArray()));
    }

    [HttpGet("recovery-readiness")]
    public Task<AdminRecoveryReadinessDto> RecoveryReadiness(CancellationToken ct) => recoveryReadiness.GetAsync(ct);

    [HttpGet("tournaments/readiness")]
    public Task<TournamentOperationalReadinessDto> TournamentReadiness(CancellationToken ct) => tournamentReadiness.GetAsync(ct);
}
