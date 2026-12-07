using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRGamePublisher(IHubContext<GameHub> gameHub, IHubContext<TournamentSpectatorHub> spectatorHub, IRealtimeResourceAccessService access, ILogger<SignalRGamePublisher> logger) : IGameRealtimePublisher
{
    private static readonly Action<ILogger, Guid, Exception?> RealtimeDeliveryFailed = LoggerMessage.Define<Guid>(
        LogLevel.Warning,
        new EventId(3201, "GameRealtimeDeliveryFailed"),
        "Game {GameId} was persisted but its realtime update could not be delivered.");

    public async Task PublishUpdatedAsync(GameDto game, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("game.updated", $"game:{game.Id:N}:{game.Revision}", game, DateTimeOffset.UtcNow);
            await gameHub.Clients.Group(GameHub.GameGroup(game.Id)).SendAsync("game.updated", envelope, cancellationToken);
            var publicTournamentIds = await access.ListPublicTournamentIdsForGameAsync(game.Id, cancellationToken);
            foreach (var tournamentId in publicTournamentIds)
            {
                var spectatorEvent = RealtimeEventEnvelope.Create("tournament.game_changed", $"tournament:{tournamentId:N}:game:{game.Id:N}:{game.Revision}", new TournamentSpectatorChangeDto(game.Id, game.Revision), DateTimeOffset.UtcNow);
                await spectatorHub.Clients.Group(TournamentSpectatorHub.SpectatorGroup(tournamentId, game.Id)).SendAsync("tournament.game_changed", spectatorEvent, cancellationToken);
            }
        }
        catch (Exception exception)
        {
            RealtimeDeliveryFailed(logger, game.Id, exception);
        }
    }
}
