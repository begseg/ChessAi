using Chess.Application.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRGameConnectionRevoker(IHubContext<GameHub> hub, GameConnectionRegistry registry) : IGameConnectionRevoker
{
    public async Task RevokeUserGameAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (var membership in registry.InvalidateAndTakeGroups(userId))
        {
            await hub.Clients.Client(membership.ConnectionId).SendAsync("game.access_revoked", cancellationToken);
            await hub.Groups.RemoveFromGroupAsync(membership.ConnectionId, membership.GroupName, cancellationToken);
        }
    }
}
