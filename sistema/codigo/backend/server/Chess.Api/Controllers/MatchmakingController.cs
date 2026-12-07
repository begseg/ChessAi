using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/game-matchmaking")]
public sealed class MatchmakingController(MatchmakingService matchmaking) : ControllerBase
{
    [HttpGet("mine")]
    public Task<MatchmakingTicketDto?> Mine(CancellationToken ct) => matchmaking.MineAsync(Actor(), ct);

    [HttpPost]
    [ProducesResponseType<MatchmakingTicketDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<MatchmakingTicketDto>> Join(JoinMatchmakingRequest request, CancellationToken ct)
    {
        var ticket = await matchmaking.JoinAsync(Actor(), request, ct);
        return CreatedAtAction(nameof(Mine), ticket);
    }

    [HttpPost("cancel")]
    public Task<MatchmakingTicketDto> Cancel(CancellationToken ct) => matchmaking.CancelAsync(Actor(), ct);

    private Guid Actor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId) ? userId : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }
}
