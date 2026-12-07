using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Games;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

[Authorize]
public sealed class GameHub(IGameStore games, IIdentityStore identities, IRealtimeResourceAccessService access, GameConnectionRegistry connections, IClock clock) : Hub
{
    public static string GameGroup(Guid gameId) => $"game:{gameId:N}";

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

    public async Task JoinGame(Guid gameId)
    {
        var generation = connections.CaptureGeneration(await ActiveActorAsync());
        var userId = await ActiveActorAsync();
        var game = await games.FindByIdAsync(gameId, Context.ConnectionAborted);
        if (game is null || game.Status != GameStatus.Active || (game.WhitePlayerId != userId && game.BlackPlayerId != userId))
            throw new HubException("Only participants in an active game may join this room.");
        var group = GameGroup(gameId);
        await JoinGroupAsync(userId, generation, group);
        if (game.IsClockPaused && string.Equals(game.Origin, "Tournament", StringComparison.OrdinalIgnoreCase) &&
            connections.HasGroup(game.WhitePlayerId, group) && connections.HasGroup(game.BlackPlayerId, group))
            await games.ResumeTournamentClockIfPausedAsync(gameId, clock.UtcNow, Context.ConnectionAborted);
    }

    public async Task LeaveGame(Guid gameId)
    {
        var group = GameGroup(gameId);
        connections.UntrackGroup(Context.ConnectionId, group);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
    }

    /// <summary>
    /// Legacy parity: game chat is RTC-only and intentionally has no database history.
    /// The server nevertheless authorizes both the sender and the game before fan-out.
    /// </summary>
    public async Task SendChatMessage(Guid gameId, string text)
    {
        var actor = await ActiveActorAsync();
        var normalized = (text ?? string.Empty).Trim();
        if (normalized.Length is < 1 or > 500)
            throw new HubException("A game chat message must contain from 1 through 500 characters.");
        if (normalized.Any(char.IsControl))
            throw new HubException("A game chat message contains unsupported control characters.");

        var game = await games.FindByIdAsync(gameId, Context.ConnectionAborted);
        if (game is null || game.Status != GameStatus.Active || (game.WhitePlayerId != actor && game.BlackPlayerId != actor))
            throw new HubException("Only participants in an active game may send chat messages.");
        var sender = await identities.FindUserByIdAsync(actor, Context.ConnectionAborted);
        if (sender is null || !sender.IsActive) throw new HubException("Invalid game session.");

        var message = new GameChatMessageDto(gameId, actor, sender.DisplayName, normalized, DateTimeOffset.UtcNow);
        var envelope = RealtimeEventEnvelope.Create("game.chat", $"game:{gameId:N}:chat:{Guid.NewGuid():N}", message, message.SentAtUtc);
        await Clients.Group(GameGroup(gameId)).SendAsync("game.chat", envelope, Context.ConnectionAborted);
    }

    private async Task<Guid> ActiveActorAsync()
    {
        var subject = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var sessionVersion = Context.User?.FindFirstValue("session_version");
        if (!Guid.TryParse(subject, out var userId) || !long.TryParse(sessionVersion, out var tokenSessionVersion) || !await access.HasActiveSessionAsync(userId, tokenSessionVersion, Context.ConnectionAborted))
            throw new HubException("Invalid game session.");
        return userId;
    }

    private async Task JoinGroupAsync(Guid userId, long generation, string groupName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
        connections.TrackGroup(Context.ConnectionId, groupName);
        if (connections.IsCurrent(userId, generation)) return;
        connections.UntrackGroup(Context.ConnectionId, groupName);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
        throw new HubException("Game access denied.");
    }
}
