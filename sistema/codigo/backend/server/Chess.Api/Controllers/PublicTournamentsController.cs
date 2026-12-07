using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/public/tournaments")]
public sealed class PublicTournamentsController(ITournamentService service) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyCollection<PublicTournamentDto>> List([FromQuery] string? search, [FromQuery] string? type, [FromQuery] string? gameMode, [FromQuery] DateOnly? startsOn, CancellationToken ct) =>
        service.ListPublicAsync(new PublicTournamentSearchQueryDto(search, type, gameMode, startsOn), ct);

    [HttpGet("{tournamentId:guid}")]
    [ProducesResponseType<PublicTournamentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PublicTournamentDto>> Get(Guid tournamentId, CancellationToken ct)
    {
        var tournament = await service.GetPublicAsync(tournamentId, ct);
        return tournament is null ? NotFound() : Ok(tournament);
    }
}
