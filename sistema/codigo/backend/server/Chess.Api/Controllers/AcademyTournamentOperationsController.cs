using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Api.Infrastructure;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

/// <summary>Scoped tournament operations: the academy relation is verified before delegating to the competition workflow.</summary>
[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.Backoffice)]
[Route("api/v1/admin/academies/{academyId:guid}/tournaments/{tournamentId:guid}")]
public sealed class AcademyTournamentOperationsController(IAcademyAdministrationService academies, ITournamentOperationsService tournaments, IArenaTournamentService arena) : ControllerBase
{
    [HttpPost("start"), EnableRateLimiting("tournament-operation")]
    public async Task<TournamentRoundDto> Start(Guid academyId, Guid tournamentId, CancellationToken ct)
    {
        await academies.EnsureCanOperateAcademyTournamentAsync(academyId, tournamentId, Actor(), ct);
        return await tournaments.StartAsync(tournamentId, Actor(), ct);
    }

    [HttpPost("rounds/next"), EnableRateLimiting("tournament-operation")]
    public async Task<TournamentRoundDto> Next(Guid academyId, Guid tournamentId, CancellationToken ct)
    {
        await academies.EnsureCanOperateAcademyTournamentAsync(academyId, tournamentId, Actor(), ct);
        return await tournaments.GenerateNextRoundAsync(tournamentId, Actor(), ct);
    }

    [HttpPost("cancel"), EnableRateLimiting("tournament-operation")]
    public async Task<IActionResult> Cancel(Guid academyId, Guid tournamentId, CancellationToken ct)
    {
        await academies.EnsureCanOperateAcademyTournamentAsync(academyId, tournamentId, Actor(), ct);
        await tournaments.CancelAsync(tournamentId, Actor(), ct);
        return NoContent();
    }

    [HttpPost("arena/start"), EnableRateLimiting("tournament-operation")]
    public async Task<ArenaTournamentStatusDto> StartArena(Guid academyId, Guid tournamentId, CancellationToken ct)
    {
        await academies.EnsureCanOperateAcademyTournamentAsync(academyId, tournamentId, Actor(), ct);
        return await arena.StartAsync(tournamentId, Actor(), ct);
    }

    [HttpPost("arena/finish"), EnableRateLimiting("tournament-operation")]
    public async Task<ArenaTournamentStatusDto> FinishArena(Guid academyId, Guid tournamentId, CancellationToken ct)
    {
        await academies.EnsureCanOperateAcademyTournamentAsync(academyId, tournamentId, Actor(), ct);
        return await arena.FinishAsync(tournamentId, Actor(), ct);
    }

    private Guid Actor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId) ? userId : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }
}
