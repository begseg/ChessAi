using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

/// <summary>
/// Security-role catalogue and membership maintenance. Role codes remain
/// immutable because they are referenced by server authorization policies.
/// </summary>
[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.UserAdministration)]
[Route("api/v1/admin/security/roles")]
public sealed class AdminRolesController(IAdminQueryService queryService, IUserAdministrationService userAdministrationService) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyCollection<AdminRoleDto>> List(CancellationToken cancellationToken) => queryService.GetRolesAsync(cancellationToken);

    [HttpGet("{role}")]
    public Task<AdminRoleDetailDto> Detail(string role, CancellationToken cancellationToken) => queryService.GetRoleAsync(role, cancellationToken);

    [HttpPut("{role}/members/{userId:guid}")]
    public Task<AdminUserDto> UpdateMember(string role, Guid userId, UpdateRoleMemberRequest request, CancellationToken cancellationToken) =>
        userAdministrationService.UpdateRoleMembershipAsync(userId, role, request.IsMember, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), cancellationToken);
}
