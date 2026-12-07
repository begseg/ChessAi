using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), Route("api/v1/admin/game-challenges")]
public sealed class AdminGameChallengesController(GameChallengeService challenges) : ControllerBase
{
    [HttpGet] public Task<IReadOnlyCollection<GameChallengeDto>> List(CancellationToken ct) => challenges.ListForAdministrationAsync(ct);
    [HttpPost("{challengeId:guid}/cancel")] public Task<GameChallengeDto> Cancel(Guid challengeId, CancelAdministrativeGameChallengeRequest request, CancellationToken ct) => challenges.CancelForAdministrationAsync(challengeId, Actor(), request.Reason, ct);
    [HttpPost("expire")] public Task<ExpireGameChallengesResultDto> Expire(CancellationToken ct) => challenges.ExpirePendingForAdministrationAsync(ct);

    private Guid Actor()
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(subject, out var userId) ? userId : throw new DomainException("identity.invalid_session", "The access token subject is invalid.");
    }
}
