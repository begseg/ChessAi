using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.TechnicalOperations)]
[Route("api/v1/admin/mercadopago")]
public sealed class AdminMercadoPagoConfigurationController(IMercadoPagoConfigurationService service) : ControllerBase
{
    [HttpGet] public Task<MercadoPagoConfigurationDto> Get(CancellationToken ct) => service.GetAsync(ct);
    [HttpPut] public Task<MercadoPagoConfigurationDto> Save(SaveMercadoPagoConfigurationRequest request, CancellationToken ct) => service.SaveAsync(Actor(), request, ct);
    [HttpPost("test")] public Task<MercadoPagoConnectionTestDto> Test(CancellationToken ct) => service.TestAsync(ct);
    private Guid Actor() => Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : throw new UnauthorizedAccessException();
}
