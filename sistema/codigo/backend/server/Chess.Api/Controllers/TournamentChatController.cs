using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController, Authorize, Route("api/v1/tournaments")]
public sealed class TournamentChatController(ITournamentChatService chat) : ControllerBase
{
    [HttpGet("{tournamentId:guid}/chat")]
    public Task<TournamentChatPageDto> List(Guid tournamentId, [FromQuery] Guid? beforeMessageId, [FromQuery] int limit = 50, CancellationToken ct = default) => chat.ListAccessibleAsync(tournamentId, Actor(), beforeMessageId, limit, ct);
    [HttpPost("{tournamentId:guid}/chat"), EnableRateLimiting("tournament-chat")]
    public Task<TournamentChatMessageDto> Send(Guid tournamentId, SendTournamentChatMessageRequest request, CancellationToken ct) => chat.SendAsync(tournamentId, Actor(), request.CommandId, request.Text, ct);
    [HttpDelete("{tournamentId:guid}/chat/{messageId:guid}")]
    public Task<TournamentChatMessageDto> Delete(Guid tournamentId, Guid messageId, CancellationToken ct) => chat.DeleteAsync(tournamentId, messageId, Actor(), ct);
    private Guid Actor() => Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var actor) ? actor : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
}
