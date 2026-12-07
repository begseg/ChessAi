using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, AllowAnonymous, Route("api/v1/public/tournaments")]
public sealed class PublicTournamentChatController(ITournamentChatService chat) : ControllerBase
{
    [HttpGet("{tournamentId:guid}/chat")]
    public Task<TournamentChatPageDto> List(Guid tournamentId, [FromQuery] Guid? beforeMessageId, [FromQuery] int limit = 50, CancellationToken ct = default) => chat.ListPublicAsync(tournamentId, beforeMessageId, limit, ct);
}
