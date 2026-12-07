using Chess.Application.Abstractions;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRBattleRushConnectionRevoker(IHubContext<BattleRushHub> hub, BattleRushConnectionRegistry registry) : IBattleRushConnectionRevoker
{
    public async Task RevokeUserBattleRushAccessAsync(Guid userId, CancellationToken cancellationToken)
    {
        foreach (var membership in registry.InvalidateAndTakeGroups(userId))
            await hub.Groups.RemoveFromGroupAsync(membership.ConnectionId, membership.GroupName, cancellationToken);
    }
}
