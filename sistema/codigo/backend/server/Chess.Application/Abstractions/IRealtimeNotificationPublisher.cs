using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IRealtimeNotificationPublisher
{
    Task PublishCreatedAsync(Guid recipientUserId, UserNotificationDto notification, CancellationToken ct);
}
