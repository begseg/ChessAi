using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Chess.Api.Controllers;
[ApiController, Authorize(Policy = ChessAuthorizationPolicies.UserAdministration), Route("api/v1/admin/users")]
public sealed class AdminUserRolesController(IUserAdministrationService service) : ControllerBase
{ [HttpPut("{userId:guid}/roles")] public Task<AdminUserDto> Update(Guid userId, UpdateUserRolesRequest request, CancellationToken ct) => service.UpdateRolesAsync(userId,request,Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!),ct);
  [HttpPut("{userId:guid}/status")] public Task<AdminUserDto> UpdateStatus(Guid userId, UpdateUserStatusRequest request, CancellationToken ct) => service.UpdateStatusAsync(userId,request,Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!),ct); }
