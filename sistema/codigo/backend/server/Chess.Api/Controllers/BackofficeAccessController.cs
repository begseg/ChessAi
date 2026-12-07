using Chess.Application.Authorization;
using Chess.Contracts.V1;
using Chess.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

/// <summary>
/// Advisory projection for the UI. Every write remains protected by the
/// matching policy and resource-scope service on the server.
/// </summary>
[ApiController, Authorize, Route("api/v1/backoffice/access")]
public sealed class BackofficeAccessController : ControllerBase
{
    [HttpGet("permissions")]
    public BackofficePermissionSnapshotDto Permissions()
    {
        var roles = User.Claims
            .Where(claim => claim.Type is "role" or "http://schemas.microsoft.com/ws/2008/06/identity/claims/role")
            .Select(claim => Enum.TryParse<SystemRole>(claim.Value, true, out var role) ? role : (SystemRole?)null)
            .Where(role => role.HasValue)
            .Select(role => SystemRoleCompatibility.Normalize(role!.Value))
            .Distinct()
            .ToArray();

        var resources = Enum.GetValues<BackofficeResource>()
            .Select(resource => new BackofficeResourcePermissionDto(resource.ToString(), BackofficePermissionMatrix.AllowedActions(roles, resource).Select(action => action.ToString()).ToArray()))
            .Where(resource => resource.Actions.Count > 0)
            .ToArray();
        return new BackofficePermissionSnapshotDto(resources);
    }
}
