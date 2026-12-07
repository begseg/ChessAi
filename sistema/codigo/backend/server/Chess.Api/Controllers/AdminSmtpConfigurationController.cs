using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration)]
[Route("api/v1/admin/smtp")]
public sealed class AdminSmtpConfigurationController(ISmtpConfigurationService service) : ControllerBase
{
    [HttpGet] public Task<SmtpConfigurationDto> Get(CancellationToken ct) => service.GetAsync(ct);
    [HttpPut] public Task<SmtpConfigurationDto> Save(SaveSmtpConfigurationRequest request, CancellationToken ct) => service.SaveAsync(Actor(), request, ct);
    [HttpPost("test")] public async Task<IActionResult> Test(SendSmtpTestRequest request, CancellationToken ct) { await service.SendTestAsync(Actor(), request.RecipientEmail, ct); return NoContent(); }
    private Guid Actor() => Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : throw new UnauthorizedAccessException();
}
