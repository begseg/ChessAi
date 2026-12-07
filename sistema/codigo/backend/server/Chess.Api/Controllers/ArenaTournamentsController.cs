using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/tournaments/arena")]
public sealed class ArenaTournamentsController(IArenaTournamentService service) : ControllerBase
{
    [HttpGet("mine")]
    public Task<IReadOnlyCollection<MyArenaTournamentDto>> Mine(CancellationToken cancellationToken) => service.ListMineAsync(GetActor(), cancellationToken);

    [HttpGet("{tournamentId:guid}/lobby/me")]
    public Task<ArenaLobbyDto> Lobby(Guid tournamentId, CancellationToken cancellationToken) => service.GetLobbyAsync(tournamentId, GetActor(), cancellationToken);

    [HttpPost("{tournamentId:guid}/lobby/heartbeat"), EnableRateLimiting("tournament-lobby")]
    public Task<ArenaLobbyDto> Heartbeat(Guid tournamentId, CancellationToken cancellationToken) => service.HeartbeatAsync(tournamentId, GetActor(), cancellationToken);

    [HttpDelete("{tournamentId:guid}/lobby/me")]
    public async Task<IActionResult> Leave(Guid tournamentId, CancellationToken cancellationToken)
    {
        await service.LeaveAsync(tournamentId, GetActor(), cancellationToken);
        return NoContent();
    }

    private Guid GetActor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId) ? userId : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }
}
