using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/public/tournaments")]
public sealed class PublicTournamentRoundsController(ITournamentOperationsService operations) : ControllerBase
{
    [HttpGet("{tournamentId:guid}/rounds/current")]
    [ProducesResponseType<TournamentRoundDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TournamentRoundDto>> Current(Guid tournamentId, CancellationToken cancellationToken)
    {
        var round = await operations.GetCurrentRoundAsync(tournamentId, cancellationToken);
        return round is null ? NotFound() : Ok(round);
    }

    [HttpGet("{tournamentId:guid}/rounds")]
    public Task<IReadOnlyCollection<TournamentRoundDto>> Rounds(Guid tournamentId, CancellationToken cancellationToken) =>
        operations.GetRoundsAsync(tournamentId, cancellationToken);

    [HttpGet("{tournamentId:guid}/standings")]
    public Task<IReadOnlyCollection<TournamentStandingDto>> Standings(Guid tournamentId, CancellationToken cancellationToken) =>
        operations.GetStandingsAsync(tournamentId, cancellationToken);

    [HttpGet("{tournamentId:guid}/live")]
    public Task<TournamentLiveStateDto> Live(Guid tournamentId, CancellationToken cancellationToken) =>
        operations.GetLiveStateAsync(tournamentId, cancellationToken);

    [HttpGet("{tournamentId:guid}/games/{gameId:guid}")]
    [ProducesResponseType<TournamentSpectatorGameDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TournamentSpectatorGameDto>> SpectatorGame(Guid tournamentId, Guid gameId, CancellationToken cancellationToken)
    {
        var game = await operations.GetSpectatorGameAsync(tournamentId, gameId, cancellationToken);
        return game is null ? NotFound() : Ok(game);
    }
}
