using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

[Authorize]
public sealed class NotificationHub(IRealtimeResourceAccessService access, NotificationConnectionRegistry connections) : Hub
{
    public static string UserGroup(Guid userId) => $"notification-user:{userId:N}";

    public override async Task OnConnectedAsync()
    {
        var subject = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var sessionVersion = Context.User?.FindFirstValue("session_version");
        if (!Guid.TryParse(subject, out var userId) || !long.TryParse(sessionVersion, out var tokenSessionVersion) || !await access.HasActiveSessionAsync(userId, tokenSessionVersion, Context.ConnectionAborted)) { Context.Abort(); return; }
        var generation = connections.CaptureGeneration(userId);
        var group = UserGroup(userId);
        await Groups.AddToGroupAsync(Context.ConnectionId, group);
        connections.Track(userId, Context.ConnectionId);
        if (!connections.IsCurrent(userId, generation))
        {
            connections.Untrack(userId, Context.ConnectionId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group);
            Context.Abort();
            return;
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var subject = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (Guid.TryParse(subject, out var userId)) connections.Untrack(userId, Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
