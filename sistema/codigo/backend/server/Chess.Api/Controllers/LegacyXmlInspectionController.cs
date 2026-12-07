using Chess.Contracts.V1;
using Chess.Application.Abstractions;
using Chess.Domain.Legacy;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = ChessAuthorizationPolicies.MigrationAdministration)]
[Route("api/v1/admin/migration/xml")]
public sealed class LegacyXmlInspectionController(ILegacyXmlStagingService staging) : ControllerBase
{
    [HttpPost("inspect")]
    public ActionResult<LegacyXmlInspectionDto> Inspect(InspectLegacyXmlRequest request)
    {
        var result = LegacyXmlInspection.Inspect(request.Xml);
        return Ok(new LegacyXmlInspectionDto(result.Kind, result.Identifier, result.ElementCount, result.CDataCount, result.Sha256, result.IsQuarantined, result.QuarantineReasons));
    }

    [HttpPost("stage")]
    public Task<LegacyXmlStagingDto> Stage(StageLegacyXmlRequest request, CancellationToken ct) => staging.StageAsync(request, Actor(), ct);

    [HttpGet("staging")]
    public Task<IReadOnlyCollection<LegacyXmlStagingDto>> List(CancellationToken ct) => staging.ListAsync(ct);

    [HttpGet("staging/summary")]
    public Task<LegacyXmlStagingSummaryDto> Summary(CancellationToken ct) => staging.GetSummaryAsync(ct);

    [HttpGet("staging/workflows/review-queue")]
    public Task<IReadOnlyCollection<LegacyWorkflowReviewQueueDto>> WorkflowReviewQueue(CancellationToken ct) => staging.ListWorkflowReviewQueueAsync(ct);

    [HttpGet("staging/{stagingId:guid}/table-contract")]
    public Task<LegacyXmlTableContractDto> TableContract(Guid stagingId, CancellationToken ct) => staging.GetTableContractAsync(stagingId, ct);

    [HttpGet("staging/{stagingId:guid}/workflow-contract")]
    public Task<LegacyWorkflowContractDto> WorkflowContract(Guid stagingId, CancellationToken ct) => staging.GetWorkflowContractAsync(stagingId, ct);

    [HttpPost("staging/{stagingId:guid}/table-contract/reviews")]
    public Task<LegacyXmlTableMappingReviewDto> ReviewTableContract(Guid stagingId, SubmitLegacyXmlTableContractReviewRequest request, CancellationToken ct) => staging.ReviewTableContractAsync(stagingId, request, Actor(), ct);

    [HttpPost("staging/{stagingId:guid}/workflow-contract/reviews")]
    public Task<LegacyWorkflowDispositionReviewDto> ReviewWorkflowContract(Guid stagingId, SubmitLegacyWorkflowDispositionReviewRequest request, CancellationToken ct) => staging.ReviewWorkflowContractAsync(stagingId, request, Actor(), ct);

    [HttpPost("staging/{stagingId:guid}/workflow-contract/activities/{activityId}/reviews")]
    public Task<LegacyWorkflowActivityDispositionReviewDto> ReviewWorkflowActivity(Guid stagingId, string activityId, SubmitLegacyWorkflowActivityDispositionReviewRequest request, CancellationToken ct) => staging.ReviewWorkflowActivityAsync(stagingId, activityId, request, Actor(), ct);

    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException());
}
