using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/bots")]
public sealed class BotsController(IBotCatalogService bots) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyCollection<ActiveBotDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyCollection<ActiveBotDto>> List(CancellationToken cancellationToken) =>
        bots.ListActiveAsync(cancellationToken);

    [HttpGet("{botId:guid}")]
    [ProducesResponseType<ActiveBotDto>(StatusCodes.Status200OK)]
    public Task<ActiveBotDto> Get(Guid botId, CancellationToken cancellationToken) =>
        bots.GetActiveAsync(botId, cancellationToken);
}
