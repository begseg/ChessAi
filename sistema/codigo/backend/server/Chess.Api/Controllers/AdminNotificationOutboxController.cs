using Chess.Contracts.V1;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chess.Api.Controllers;

[ApiController, Authorize(Policy = ChessAuthorizationPolicies.TechnicalOperations), Route("api/v1/admin/system/notification-outbox")]
public sealed class AdminNotificationOutboxController(ChessDbContext db, Chess.Application.Abstractions.IClock clock) : ControllerBase
{
    [HttpGet]
    public async Task<NotificationOutboxStatusDto> Get(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var messages = db.NotificationOutboxMessages.AsNoTracking();
        var pending = messages.Where(item => item.DeliveredAtUtc == null);
        return new NotificationOutboxStatusDto(
            await pending.CountAsync(item => (item.DispatchLeaseExpiresAtUtc == null || item.DispatchLeaseExpiresAtUtc <= now) && (item.NextAttemptAtUtc == null || item.NextAttemptAtUtc <= now), ct),
            await pending.CountAsync(item => item.NextAttemptAtUtc != null && item.NextAttemptAtUtc > now, ct),
            await pending.CountAsync(item => item.DispatchLeaseExpiresAtUtc != null && item.DispatchLeaseExpiresAtUtc > now, ct),
            await messages.CountAsync(item => item.DeliveredAtUtc != null, ct),
            await pending.CountAsync(item => item.AttemptCount > 0, ct),
            await pending.OrderBy(item => item.OccurredAtUtc).Select(item => (DateTimeOffset?)item.OccurredAtUtc).FirstOrDefaultAsync(ct));
    }
}
