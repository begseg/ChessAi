using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, Authorize(Policy = ChessAuthorizationPolicies.AuditAdministration), Route("api/v1/admin/audit")]
public sealed class AdminAuditController(IAuditQueryService service, IClassroomRecordingRetentionAuditQueryService retentionAudit) : ControllerBase
{
    [HttpGet] public Task<IReadOnlyCollection<AuditEventDto>> List([FromQuery] int take = 100, CancellationToken ct = default) => service.ListAsync(take, ct);
  [HttpGet("search")] public Task<AuditEventPageDto> Search([FromQuery] string? search, [FromQuery] string? method, [FromQuery] int? statusCode, [FromQuery] string? decision, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default) => service.SearchAsync(search, method, statusCode, decision, page, pageSize, ct);
    [HttpGet("recording-retention")] public Task<IReadOnlyCollection<ClassroomRecordingRetentionAuditDto>> ListRecordingRetention([FromQuery] int take = 100, CancellationToken ct = default) => retentionAudit.ListAsync(take, ct);
}
