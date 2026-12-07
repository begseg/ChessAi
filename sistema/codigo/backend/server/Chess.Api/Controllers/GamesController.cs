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
[Route("api/v1/games")]
public sealed class GamesController(GameService gameService, GameChallengeService challenges) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<GameDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GameDto>> Create(CreateGameRequest request, CancellationToken cancellationToken)
    {
        var playerId = GetPlayerId();
        var game = await gameService.CreateAsync(playerId, request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { gameId = game.Id }, game);
    }

    [HttpGet("{gameId:guid}")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> Get(Guid gameId, CancellationToken cancellationToken) =>
        Ok(await gameService.GetAsync(gameId, GetPlayerId(), cancellationToken));

    [HttpGet("mine")]
    public Task<IReadOnlyCollection<GameDto>> Mine(CancellationToken cancellationToken) => gameService.ListMineAsync(GetPlayerId(), cancellationToken);

    [HttpPost("{gameId:guid}/moves")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> Move(Guid gameId, MakeGameMoveRequest request, CancellationToken cancellationToken) =>
        Ok(await gameService.MoveAsync(gameId, GetPlayerId(), request, cancellationToken));

    [HttpPost("{gameId:guid}/resign")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> Resign(Guid gameId, CancellationToken cancellationToken) =>
        Ok(await gameService.ResignAsync(gameId, GetPlayerId(), cancellationToken));

    [HttpPost("{gameId:guid}/cancel")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> CancelBeforeFirstMove(Guid gameId, CancellationToken cancellationToken) =>
        Ok(await gameService.CancelBeforeFirstMoveAsync(gameId, GetPlayerId(), cancellationToken));

    [HttpPost("{gameId:guid}/draw-offer")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> OfferDraw(Guid gameId, CancellationToken cancellationToken) =>
        Ok(await gameService.OfferDrawAsync(gameId, GetPlayerId(), cancellationToken));

    [HttpPost("{gameId:guid}/draw-offer/accept")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> AcceptDraw(Guid gameId, CancellationToken cancellationToken) =>
        Ok(await gameService.AcceptDrawAsync(gameId, GetPlayerId(), cancellationToken));

    [HttpPost("{gameId:guid}/draw-offer/decline")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> DeclineDraw(Guid gameId, CancellationToken cancellationToken) =>
        Ok(await gameService.DeclineDrawAsync(gameId, GetPlayerId(), cancellationToken));

    [HttpPost("{gameId:guid}/draw-offer/withdraw")]
    [ProducesResponseType<GameDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<GameDto>> WithdrawDraw(Guid gameId, CancellationToken cancellationToken) =>
        Ok(await gameService.WithdrawDrawAsync(gameId, GetPlayerId(), cancellationToken));

    [HttpPost("{gameId:guid}/rematch")]
    [ProducesResponseType<GameChallengeDto>(StatusCodes.Status202Accepted)]
    public async Task<ActionResult<GameChallengeDto>> Rematch(Guid gameId, CancellationToken cancellationToken)
    {
        var request = await challenges.CreateRematchAsync(GetPlayerId(), gameId, cancellationToken);
        return Accepted(request);
    }

    private Guid GetPlayerId()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId)
            ? userId
            : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }
}
