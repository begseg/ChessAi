using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class NotificationService(ChessDbContext db, IClock clock) : INotificationService
{
    public async Task<IReadOnlyCollection<UserNotificationDto>> ListMineAsync(Guid userId, CancellationToken ct)
    {
        var notifications = await db.UserNotifications.AsNoTracking().Where(x => x.RecipientUserId == userId).OrderBy(x => x.ReadAtUtc.HasValue).ThenByDescending(x => x.CreatedAtUtc).Take(50).ToListAsync(ct);
        return notifications.Select(notification => new UserNotificationDto(notification.Id, notification.Type, notification.Title, notification.Body, notification.PublicTargetPath, notification.CreatedAtUtc, notification.ReadAtUtc)).ToArray();
    }
    public async Task MarkReadAsync(Guid notificationId, Guid userId, CancellationToken ct) { var notification = await db.UserNotifications.SingleOrDefaultAsync(x => x.Id == notificationId && x.RecipientUserId == userId, ct) ?? throw new DomainException("notification.not_found", "Notification was not found."); notification.MarkRead(clock.UtcNow); await db.SaveChangesAsync(ct); }
}
