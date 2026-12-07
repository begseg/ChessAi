using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Chess.Infrastructure.Persistence;

internal sealed class NotificationOutboxDeliveryService(ChessDbContext db, IRealtimeNotificationPublisher publisher, IClock clock, ILogger<NotificationOutboxDeliveryService> logger, NotificationOutboxMetrics metrics) : INotificationOutboxDeliveryService
{
    private static readonly Action<ILogger, Guid, Exception?> LogDeliveryFailure = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(1101, "NotificationOutboxDeliveryFailure"), "Notification outbox delivery failed for {OutboxMessageId}.");
    public async Task<int> DispatchBatchAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var candidates = await db.NotificationOutboxMessages.AsNoTracking()
            .Where(message => message.DeliveredAtUtc == null && (message.DispatchLeaseExpiresAtUtc == null || message.DispatchLeaseExpiresAtUtc <= now) && (message.NextAttemptAtUtc == null || message.NextAttemptAtUtc <= now))
            .OrderBy(message => message.OccurredAtUtc).Select(message => new OutboxClaimCandidate(message.Id, message.RowVersion)).Take(25).ToListAsync(ct);
        var dispatched = 0;
        foreach (var candidate in candidates)
        {
            var messageId = candidate.Id;
            var leaseId = Guid.NewGuid();
            var leaseExpiresAt = now.AddMinutes(1);
            var claimed = await TryClaimAsync(candidate, leaseId, leaseExpiresAt, now, ct);
            if (!claimed) continue;
            var item = await (from message in db.NotificationOutboxMessages
                              join notification in db.UserNotifications on message.UserNotificationId equals notification.Id
                              where message.Id == messageId
                              select new { Message = message, Notification = notification }).SingleAsync(ct);
            var publishStopwatch = Stopwatch.StartNew();
            try
            {
                await publisher.PublishCreatedAsync(item.Message.RecipientUserId, new UserNotificationDto(item.Notification.Id, item.Notification.Type, item.Notification.Title, item.Notification.Body, item.Notification.PublicTargetPath, item.Notification.CreatedAtUtc, item.Notification.ReadAtUtc), ct);
                item.Message.MarkDelivered(leaseId, clock.UtcNow);
                metrics.RecordDelivery("succeeded", publishStopwatch.ElapsedMilliseconds);
                dispatched++;
            }
            catch (Exception exception)
            {
                item.Message.MarkFailed(leaseId, exception.Message, clock.UtcNow.Add(RetryDelay(item.Message.AttemptCount + 1)));
                metrics.RecordDelivery("failed", publishStopwatch.ElapsedMilliseconds);
                LogDeliveryFailure(logger, item.Message.Id, exception);
            }
        }
        if (candidates.Count > 0) await db.SaveChangesAsync(ct);
        return dispatched;
    }

    private async Task<bool> TryClaimAsync(OutboxClaimCandidate candidate, Guid leaseId, DateTimeOffset leaseExpiresAt, DateTimeOffset now, CancellationToken ct)
    {
        if (db.Database.IsRelational())
        {
            // The snapshot's rowversion turns the lease into a compare-and-swap: only the first
            // dispatcher that observed this version may change it and publish the notification.
            var updated = await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE [notification].[OutboxMessages]
                SET [DispatchLeaseId] = {leaseId}, [DispatchLeaseExpiresAtUtc] = {leaseExpiresAt}
                WHERE [Id] = {candidate.Id}
                  AND [RowVersion] = {candidate.RowVersion}
                  AND [DeliveredAtUtc] IS NULL
                  AND ([DispatchLeaseExpiresAtUtc] IS NULL OR [DispatchLeaseExpiresAtUtc] <= {now})
                  AND ([NextAttemptAtUtc] IS NULL OR [NextAttemptAtUtc] <= {now});
                """, ct);
            return updated == 1;
        }
        var message = await db.NotificationOutboxMessages.SingleOrDefaultAsync(item => item.Id == candidate.Id, ct);
        if (message is null || !message.TryAcquireDispatchLease(leaseId, now, TimeSpan.FromMinutes(1))) return false;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private sealed record OutboxClaimCandidate(Guid Id, byte[] RowVersion);

    private static TimeSpan RetryDelay(int failedAttempt) => TimeSpan.FromSeconds(Math.Min(300, 1 << Math.Min(8, Math.Max(0, failedAttempt - 1))));
}
