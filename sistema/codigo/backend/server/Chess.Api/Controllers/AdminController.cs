using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration)]
[Route("api/v1/admin")]
public sealed class AdminController(IAdminQueryService queryService) : ControllerBase
{
    [HttpGet("summary")]
    public Task<AdminSummaryDto> Summary(CancellationToken cancellationToken) => queryService.GetSummaryAsync(cancellationToken);
}
