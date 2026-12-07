using Chess.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace Chess.Api.Controllers;

[ApiController, Authorize, Route("api/v1/notifications")]
public sealed class NotificationsController(INotificationService service) : ControllerBase
{
    private Guid UserId() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
    [HttpGet] public Task<IReadOnlyCollection<Chess.Contracts.V1.UserNotificationDto>> Mine(CancellationToken ct) => service.ListMineAsync(UserId(), ct);
    [HttpPost("{notificationId:guid}/read")] public async Task<IActionResult> Read(Guid notificationId, CancellationToken ct) { await service.MarkReadAsync(notificationId, UserId(), ct); return NoContent(); }
}
