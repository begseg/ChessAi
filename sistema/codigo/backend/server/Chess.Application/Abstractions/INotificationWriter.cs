namespace Chess.Application.Abstractions;

/// <summary>
/// Stages a persisted user notification and its outbox message in the current unit of work.
/// The caller remains responsible for committing the surrounding aggregate transaction.
/// </summary>
public interface INotificationWriter
{
    Task EnqueueAsync(Guid recipientUserId, string type, string title, string body, string? targetPath, DateTimeOffset occurredAtUtc, CancellationToken ct);
}
