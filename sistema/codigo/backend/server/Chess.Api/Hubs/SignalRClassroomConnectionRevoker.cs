using Chess.Application.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRClassroomConnectionRevoker(IHubContext<ClassroomHub> hub, ClassroomConnectionRegistry registry) : IClassroomConnectionRevoker
{
    public async Task RevokeUserClassroomAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        var invalidation = registry.InvalidateAndTakeGroups(userId);
        foreach (var membership in invalidation.Groups)
        {
            await hub.Groups.RemoveFromGroupAsync(membership.ConnectionId, membership.GroupName, cancellationToken);
        }
        foreach (var change in invalidation.PresenceChanges)
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(change.ClassroomSessionId)).SendAsync("classroom.participant.presence.updated", change, cancellationToken);
    }
}
