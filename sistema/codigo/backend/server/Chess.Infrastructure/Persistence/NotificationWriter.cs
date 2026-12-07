using Chess.Application.Abstractions;
using Chess.Domain.Academy;

namespace Chess.Infrastructure.Persistence;

/// <summary>
/// Uses the scoped ChessDbContext so notification and domain state commit atomically.
/// Delivery is deliberately deferred to the durable outbox dispatcher.
/// </summary>
internal sealed class NotificationWriter(ChessDbContext db) : INotificationWriter
{
    public Task EnqueueAsync(Guid recipientUserId, string type, string title, string body, string? targetPath, DateTimeOffset occurredAtUtc, CancellationToken ct)
    {
        var notification = UserNotification.Create(recipientUserId, type, title, body, targetPath, occurredAtUtc);
        db.UserNotifications.Add(notification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, occurredAtUtc));
        return Task.CompletedTask;
    }
}
