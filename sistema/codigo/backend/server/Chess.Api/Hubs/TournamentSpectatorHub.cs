using Chess.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

[AllowAnonymous]
public sealed class TournamentSpectatorHub(ITournamentOperationsService tournaments) : Hub
{
    public static string SpectatorGroup(Guid tournamentId, Guid gameId) => $"tournament-spectator:{tournamentId:N}:{gameId:N}";

    public async Task JoinSpectatorGame(Guid tournamentId, Guid gameId)
    {
        var game = await tournaments.GetSpectatorGameAsync(tournamentId, gameId, Context.ConnectionAborted);
        if (game is null) throw new HubException("The public tournament game was not found.");
        await Groups.AddToGroupAsync(Context.ConnectionId, SpectatorGroup(tournamentId, gameId), Context.ConnectionAborted);
    }

    public Task LeaveSpectatorGame(Guid tournamentId, Guid gameId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, SpectatorGroup(tournamentId, gameId), Context.ConnectionAborted);
}
