using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/features")]
public sealed class FeaturesController(IFeatureFlagService featureFlags) : ControllerBase
{
    [HttpGet]
    public ActionResult<IReadOnlyDictionary<string, bool>> Get()
    {
        if (!Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
            return Unauthorized();

        return Ok(featureFlags.EvaluateKnownFlags(userId));
    }
}
