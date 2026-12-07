using System.IdentityModel.Tokens.Jwt;
using Chess.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

[Authorize]
public sealed class TournamentChatHub(ITournamentChatService chat) : Hub
{
    public static string TournamentGroup(Guid tournamentId) => $"tournament-chat:{tournamentId:N}";
    public async Task JoinTournamentChat(Guid tournamentId)
    {
        await chat.EnsureRealtimeAccessAsync(tournamentId, Actor(), Context.ConnectionAborted);
        await Groups.AddToGroupAsync(Context.ConnectionId, TournamentGroup(tournamentId), Context.ConnectionAborted);
    }
    public Task LeaveTournamentChat(Guid tournamentId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, TournamentGroup(tournamentId), Context.ConnectionAborted);
    private Guid Actor() => Guid.TryParse(Context.User?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value, out var actor) ? actor : throw new HubException("The authenticated tournament chat identity is invalid.");
}
