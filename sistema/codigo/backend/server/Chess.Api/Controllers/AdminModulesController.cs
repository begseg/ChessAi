using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Chess.Api.Controllers;
[ApiController, Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), Route("api/v1/admin/modules")]
public sealed class AdminModulesController(IBackofficeModulesService service) : ControllerBase
{
 [HttpGet] public Task<IReadOnlyCollection<BackofficeModuleItemDto>> List(CancellationToken ct) => service.ListAsync(ct);
 [HttpPost] public Task<BackofficeModuleItemDto> Create(CreateBackofficeModuleItemRequest request, CancellationToken ct) { var sub=User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException(); return service.CreateAsync(request,Guid.Parse(sub),ct); }
 [HttpPut("{id:guid}")] public Task<BackofficeModuleItemDto> Update(Guid id, UpdateBackofficeModuleItemRequest request, CancellationToken ct) { var sub=User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException(); return service.UpdateAsync(id, request, Guid.Parse(sub), ct); }
 [HttpDelete("{id:guid}")]
 public async Task<IActionResult> Archive(Guid id, [FromQuery] string module, CancellationToken ct)
 {
  var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException();
  await service.ArchiveAsync(id, module, Guid.Parse(sub), ct);
  return NoContent();
 }
 [HttpPost("{id:guid}/restore")]
 public async Task<IActionResult> Restore(Guid id, [FromQuery] string module, CancellationToken ct)
 {
  var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException();
  await service.RestoreAsync(id, module, Guid.Parse(sub), ct);
  return NoContent();
 }
 [HttpDelete("{id:guid}/permanent")]
 public async Task<IActionResult> PermanentlyDelete(Guid id, [FromQuery] string module, CancellationToken ct)
 {
  var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException();
  await service.PermanentlyDeleteAsync(id, module, Guid.Parse(sub), ct);
  return NoContent();
 }
}
