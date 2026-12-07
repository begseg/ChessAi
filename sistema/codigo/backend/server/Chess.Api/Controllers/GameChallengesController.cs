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
[Route("api/v1/game-challenges")]
public sealed class GameChallengesController(GameChallengeService challenges) : ControllerBase
{
    [HttpGet("players")]
    public Task<IReadOnlyCollection<PlayerDirectoryEntryDto>> Players([FromQuery] string? search, [FromQuery] bool onlineOnly = false, CancellationToken ct = default) => challenges.FindPlayersAsync(Actor(), search, onlineOnly, ct);

    [HttpGet("mine")]
    public Task<IReadOnlyCollection<GameChallengeDto>> Mine(CancellationToken ct) => challenges.ListMineAsync(Actor(), ct);

    [HttpGet("available")]
    public Task<IReadOnlyCollection<GameChallengeDto>> Available(CancellationToken ct) => challenges.ListAvailableAsync(Actor(), ct);

    [HttpPost]
    [ProducesResponseType<GameChallengeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GameChallengeDto>> Create(CreateGameChallengeRequest request, CancellationToken ct)
    {
        var challenge = await challenges.CreateAsync(Actor(), request, ct);
        return CreatedAtAction(nameof(Mine), challenge);
    }

    [HttpPost("open")]
    [ProducesResponseType<GameChallengeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<GameChallengeDto>> CreateOpen(CreateOpenGameChallengeRequest request, CancellationToken ct)
    {
        var challenge = await challenges.CreateOpenAsync(Actor(), request, ct);
        return CreatedAtAction(nameof(Mine), challenge);
    }

    [HttpPost("{challengeId:guid}/accept")]
    public Task<GameChallengeDto> Accept(Guid challengeId, CancellationToken ct) => challenges.AcceptAsync(Actor(), challengeId, ct);

    [HttpPost("{challengeId:guid}/decline")]
    public Task<GameChallengeDto> Decline(Guid challengeId, CancellationToken ct) => challenges.DeclineAsync(Actor(), challengeId, ct);

    [HttpPost("{challengeId:guid}/cancel")]
    public Task<GameChallengeDto> Cancel(Guid challengeId, CancellationToken ct) => challenges.CancelAsync(Actor(), challengeId, ct);

    private Guid Actor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId) ? userId : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }
}
