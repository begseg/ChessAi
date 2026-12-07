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
[Route("api/v1/tournaments")]
public sealed class TournamentRegistrationsController(ITournamentService service, ITournamentOperationsService operations) : ControllerBase
{
    [HttpGet("mine")]
    public Task<IReadOnlyCollection<PublicTournamentDto>> Mine(CancellationToken ct) => service.ListMineAsync(GetActor(), ct);

    [HttpGet("{tournamentId:guid}")]
    public Task<PublicTournamentDto> Get(Guid tournamentId, CancellationToken ct) => service.GetAccessibleAsync(tournamentId, GetActor(), ct);

    [HttpGet("{tournamentId:guid}/rounds")]
    public async Task<IReadOnlyCollection<TournamentRoundDto>> Rounds(Guid tournamentId, CancellationToken ct)
    {
        await service.EnsureCanAccessAsync(tournamentId, GetActor(), ct);
        return (await operations.GetAdministrationOverviewAsync(tournamentId, ct)).Rounds;
    }

    [HttpGet("{tournamentId:guid}/standings")]
    public async Task<IReadOnlyCollection<TournamentStandingDto>> Standings(Guid tournamentId, CancellationToken ct)
    {
        await service.EnsureCanAccessAsync(tournamentId, GetActor(), ct);
        return await operations.GetStandingsForAdministrationAsync(tournamentId, ct);
    }

    [HttpGet("{tournamentId:guid}/live")]
    public async Task<TournamentLiveStateDto> Live(Guid tournamentId, CancellationToken ct)
    {
        await service.EnsureCanAccessAsync(tournamentId, GetActor(), ct);
        return await operations.GetLiveStateForAdministrationAsync(tournamentId, ct);
    }

    [HttpPost("{tournamentId:guid}/lobby/heartbeat"), EnableRateLimiting("tournament-lobby")]
    public async Task<TournamentLiveStateDto> HeartbeatLobby(Guid tournamentId, CancellationToken ct)
    {
        await service.EnsureCanAccessAsync(tournamentId, GetActor(), ct);
        return await operations.HeartbeatLobbyAsync(tournamentId, GetActor(), ct);
    }

    [HttpDelete("{tournamentId:guid}/lobby/me")]
    public async Task<IActionResult> LeaveLobby(Guid tournamentId, CancellationToken ct)
    {
        await operations.LeaveLobbyAsync(tournamentId, GetActor(), ct);
        return NoContent();
    }

    [HttpGet("{tournamentId:guid}/games/{gameId:guid}")]
    public async Task<ActionResult<TournamentSpectatorGameDto>> Game(Guid tournamentId, Guid gameId, CancellationToken ct)
    {
        await service.EnsureCanAccessAsync(tournamentId, GetActor(), ct);
        var game = await operations.GetSpectatorGameForAdministrationAsync(tournamentId, gameId, ct);
        return game is null ? NotFound() : Ok(game);
    }

    [HttpPost("{tournamentId:guid}/invitations/redeem"), EnableRateLimiting("tournament-registration")]
    public Task<TournamentInvitationDto> Redeem(Guid tournamentId, RedeemTournamentInvitationRequest request, CancellationToken ct) =>
        service.RedeemInvitationAsync(tournamentId, GetActor(), request.Code, ct);

    [HttpGet("{tournamentId:guid}/registrations/me")]
    public Task<TournamentRegistrationStatusDto> Status(Guid tournamentId, CancellationToken ct) => service.GetRegistrationStatusAsync(tournamentId, GetActor(), ct);

    [HttpPost("{tournamentId:guid}/registrations/me"), EnableRateLimiting("tournament-registration")]
    public Task<TournamentRegistrationDto> Register(Guid tournamentId, CancellationToken ct)
    {
        return service.RegisterAsync(tournamentId, GetActor(), ct);
    }

    [HttpDelete("{tournamentId:guid}/registrations/me"), EnableRateLimiting("tournament-registration")]
    public Task<TournamentRegistrationDto> Withdraw(Guid tournamentId, CancellationToken ct)
    {
        return service.WithdrawAsync(tournamentId, GetActor(), ct);
    }

    private Guid GetActor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(subject, out var userId))
        {
            throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
        }
        return userId;
    }
}
