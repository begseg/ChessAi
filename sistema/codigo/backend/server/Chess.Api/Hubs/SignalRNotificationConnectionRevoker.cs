using Chess.Application.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRNotificationConnectionRevoker(IHubContext<NotificationHub> hub, NotificationConnectionRegistry registry) : INotificationConnectionRevoker
{
    public async Task RevokeUserNotificationAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        var group = NotificationHub.UserGroup(userId);
        foreach (var connectionId in registry.InvalidateAndTakeConnections(userId))
        {
            await hub.Groups.RemoveFromGroupAsync(connectionId, group, cancellationToken);
        }
    }
}
