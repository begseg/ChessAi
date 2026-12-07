using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), Route("api/v1/admin/games")]
public sealed class AdminGamesController(IGameArbitrationService games) : ControllerBase
{
    [HttpGet]
    public Task<AdminGamePageDto> Search([FromQuery] string? search, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 25, CancellationToken ct = default) => games.SearchAsync(search, status, page, pageSize, ct);

    [HttpGet("{gameId:guid}")] public Task<AdminGameDetailDto> Get(Guid gameId, CancellationToken ct) => games.GetAsync(gameId, ct);
    [HttpPost("{gameId:guid}/pause")] public Task<AdminGameDetailDto> Pause(Guid gameId, GameArbitrationReasonRequest request, CancellationToken ct) => games.PauseAsync(gameId, Actor(), request.Reason, ct);
    [HttpPost("{gameId:guid}/resume")] public Task<AdminGameDetailDto> Resume(Guid gameId, GameArbitrationReasonRequest request, CancellationToken ct) => games.ResumeAsync(gameId, Actor(), request.Reason, ct);
    [HttpPost("{gameId:guid}/resolve")] public Task<AdminGameDetailDto> Resolve(Guid gameId, ResolveAdministrativeGameRequest request, CancellationToken ct) => games.ResolveAsync(gameId, Actor(), request.Result, request.Reason, ct);
    [HttpPost("{gameId:guid}/forfeit")] public Task<AdminGameDetailDto> Forfeit(Guid gameId, ForfeitAdministrativeGameRequest request, CancellationToken ct) => games.ForfeitAsync(gameId, Actor(), request.LosingPlayerId, request.Reason, ct);
    [HttpPost("{gameId:guid}/cancel")] public Task<AdminGameDetailDto> Cancel(Guid gameId, GameArbitrationReasonRequest request, CancellationToken ct) => games.CancelAsync(gameId, Actor(), request.Reason, ct);

    private Guid Actor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId) ? userId : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }
}
