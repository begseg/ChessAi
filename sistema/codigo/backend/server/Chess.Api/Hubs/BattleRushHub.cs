using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

[Authorize]
public sealed class BattleRushHub(IRealtimeResourceAccessService access, BattleRushConnectionRegistry connections, ChessDbContext db) : Hub
{
    public static string BattleGroup(Guid battleId) => $"battle-rush:{battleId:N}";

    public override async Task OnConnectedAsync()
    {
        connections.TrackConnection(await ActiveActorAsync(), Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var subject = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (Guid.TryParse(subject, out var userId)) connections.UntrackConnection(userId, Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinBattle(Guid battleId)
    {
        var generation = connections.CaptureGeneration(await ActiveActorAsync());
        var userId = await ActiveActorAsync();
        if (!await access.HasLiveBattleRushAccessAsync(battleId, userId, Context.ConnectionAborted))
            throw new HubException("Only participants in an active Battle Rush may join this room.");
        await JoinGroupAsync(userId, generation, BattleGroup(battleId));
    }

    // Presence is intentionally transient: a disconnected player is never
    // returned as a random Battle Rush rival.
    public async Task<AvailableBattleOpponent?> FindAvailableOpponent()
    {
        var actor = await ActiveActorAsync();
        var available = connections.ConnectedUserIds.Where(candidate => candidate != actor).OrderBy(_ => Random.Shared.Next()).ToArray();
        if (available.Length == 0) return null;
        var user = await db.Users.AsNoTracking().Where(item => available.Contains(item.Id) && item.IsActive)
            .OrderBy(item => item.DisplayName).Select(item => new { item.Id, item.DisplayName }).FirstOrDefaultAsync(Context.ConnectionAborted);
        return user is null ? null : new AvailableBattleOpponent(user.Id, user.DisplayName);
    }

    private async Task<Guid> ActiveActorAsync()
    {
        var subject = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var sessionVersion = Context.User?.FindFirstValue("session_version");
        if (!Guid.TryParse(subject, out var userId) || !long.TryParse(sessionVersion, out var tokenSessionVersion) || !await access.HasActiveSessionAsync(userId, tokenSessionVersion, Context.ConnectionAborted))
            throw new HubException("Invalid Battle Rush session.");
        return userId;
    }

    private async Task JoinGroupAsync(Guid userId, long generation, string groupName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
        connections.TrackGroup(Context.ConnectionId, groupName);
        if (connections.IsCurrent(userId, generation)) return;
        connections.UntrackGroup(Context.ConnectionId, groupName);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
        throw new HubException("Battle Rush access denied.");
    }
}

public sealed record AvailableBattleOpponent(Guid UserId, string DisplayName);
