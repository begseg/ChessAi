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
[Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration)]
[Route("api/v1/admin/tournaments")]
public sealed class AdminTournamentRoundsController(ITournamentOperationsService operations, IArenaTournamentService arena, ITournamentService tournaments) : ControllerBase
{
    [HttpPost("{tournamentId:guid}/publish"), EnableRateLimiting("tournament-operation")]
    public Task<PublicTournamentDto> Publish(Guid tournamentId, CancellationToken cancellationToken) => tournaments.PublishAsync(tournamentId, cancellationToken);

    [HttpGet("{tournamentId:guid}/invitations")]
    public Task<IReadOnlyCollection<TournamentInvitationDto>> Invitations(Guid tournamentId, CancellationToken cancellationToken) => tournaments.ListInvitationsAsync(tournamentId, cancellationToken);

    [HttpPost("{tournamentId:guid}/invitations"), EnableRateLimiting("tournament-operation")]
    public Task<TournamentInvitationDto> CreateInvitation(Guid tournamentId, CreateTournamentInvitationRequest request, CancellationToken cancellationToken) => tournaments.CreateInvitationAsync(tournamentId, GetActor(), request.ExpiresInHours, cancellationToken);

    [HttpDelete("{tournamentId:guid}/invitations/{invitationId:guid}"), EnableRateLimiting("tournament-operation")]
    public async Task<IActionResult> RevokeInvitation(Guid tournamentId, Guid invitationId, CancellationToken cancellationToken)
    {
        await tournaments.RevokeInvitationAsync(tournamentId, invitationId, cancellationToken);
        return NoContent();
    }
    [HttpGet("{tournamentId:guid}/rounds/current")]
    [ProducesResponseType<TournamentRoundDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CurrentRound(Guid tournamentId, CancellationToken cancellationToken)
    {
        var round = await operations.GetCurrentRoundForAdministrationAsync(tournamentId, cancellationToken);
        return round is null ? NoContent() : Ok(round);
    }

    [HttpGet("{tournamentId:guid}/standings")]
    [ProducesResponseType<IReadOnlyCollection<TournamentStandingDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyCollection<TournamentStandingDto>> Standings(Guid tournamentId, CancellationToken cancellationToken) =>
        operations.GetStandingsForAdministrationAsync(tournamentId, cancellationToken);

    [HttpGet("{tournamentId:guid}/live")]
    public Task<TournamentLiveStateDto> Live(Guid tournamentId, CancellationToken cancellationToken) =>
        operations.GetLiveStateForAdministrationAsync(tournamentId, cancellationToken);

    [HttpGet("{tournamentId:guid}/participants")]
    [ProducesResponseType<IReadOnlyCollection<TournamentParticipantAdministrationDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyCollection<TournamentParticipantAdministrationDto>> Participants(Guid tournamentId, CancellationToken cancellationToken) =>
        operations.GetParticipantsForAdministrationAsync(tournamentId, cancellationToken);

    [HttpGet("{tournamentId:guid}/overview")]
    public Task<TournamentAdministrationOverviewDto> Overview(Guid tournamentId, CancellationToken cancellationToken) =>
        operations.GetAdministrationOverviewAsync(tournamentId, cancellationToken);

    [HttpPost("{tournamentId:guid}/start"), EnableRateLimiting("tournament-operation")]
    [ProducesResponseType<TournamentRoundDto>(StatusCodes.Status200OK)]
    public Task<TournamentRoundDto> Start(Guid tournamentId, CancellationToken cancellationToken) => operations.StartAsync(tournamentId, GetActor(), cancellationToken);

    [HttpPost("{tournamentId:guid}/cancel"), EnableRateLimiting("tournament-operation")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(Guid tournamentId, CancellationToken cancellationToken)
    {
        await operations.CancelAsync(tournamentId, GetActor(), cancellationToken);
        return NoContent();
    }

    [HttpPost("{tournamentId:guid}/rounds/next"), EnableRateLimiting("tournament-operation")]
    [ProducesResponseType<TournamentRoundDto>(StatusCodes.Status200OK)]
    public Task<TournamentRoundDto> Next(Guid tournamentId, CancellationToken cancellationToken) => operations.GenerateNextRoundAsync(tournamentId, GetActor(), cancellationToken);

    [HttpPost("{tournamentId:guid}/arena/start"), EnableRateLimiting("tournament-operation")]
    public Task<ArenaTournamentStatusDto> StartArena(Guid tournamentId, CancellationToken cancellationToken) => arena.StartAsync(tournamentId, GetActor(), cancellationToken);

    [HttpPost("{tournamentId:guid}/arena/finish"), EnableRateLimiting("tournament-operation")]
    public Task<ArenaTournamentStatusDto> FinishArena(Guid tournamentId, CancellationToken cancellationToken) => arena.FinishAsync(tournamentId, GetActor(), cancellationToken);

    [HttpGet("{tournamentId:guid}/arena/status")]
    public Task<ArenaTournamentStatusDto> ArenaStatus(Guid tournamentId, CancellationToken cancellationToken) => arena.GetAdministrationStatusAsync(tournamentId, cancellationToken);

    private Guid GetActor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId) ? userId : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }

    [HttpPost("{tournamentId:guid}/pair"), EnableRateLimiting("tournament-operation")]
    public async Task<ActionResult<TournamentPairingCommandDto>> Pair(Guid tournamentId, CancellationToken cancellationToken)
    {
        var result = await operations.PairAsync(tournamentId, GetActor(), cancellationToken);
        return Ok(result);
    }
}
