using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRNotificationPublisher(IHubContext<NotificationHub> hub) : IRealtimeNotificationPublisher
{
    public Task PublishCreatedAsync(Guid recipientUserId, UserNotificationDto notification, CancellationToken ct)
    {
        var envelope = RealtimeEventEnvelope.Create("notification.created", $"notification:{notification.Id:N}", notification, notification.CreatedAtUtc);
        return hub.Clients.Group(NotificationHub.UserGroup(recipientUserId)).SendAsync("notification.created", envelope, ct);
    }
}
