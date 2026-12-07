using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

/// <summary>
/// Authenticated self-service management. It intentionally does not use the privileged Backoffice policy.
/// </summary>
[ApiController]
[Authorize]
[Route("api/v1/management")]
public sealed class ManagementController(IAcademyAdministrationService academies) : ControllerBase
{
    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpGet("academies")]
    public Task<IReadOnlyCollection<AcademyDto>> ListMyAcademies(CancellationToken ct) => academies.ListMyAcademiesAsync(Actor(), ct);

    [HttpGet("countries")]
    public Task<IReadOnlyCollection<CountryDto>> ListCountries(CancellationToken ct) => academies.ListCountriesAsync(ct);

    [HttpPost("academies")]
    public Task<AcademyDto> CreateMyAcademy(CreateAcademyRequest request, CancellationToken ct) => academies.CreateMyAcademyAsync(request, Actor(), ct);
}
