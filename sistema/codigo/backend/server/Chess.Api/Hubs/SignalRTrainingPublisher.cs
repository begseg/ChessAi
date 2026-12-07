using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRTrainingPublisher(IHubContext<BattleRushHub> hub, ILogger<SignalRTrainingPublisher> logger) : ITrainingRealtimePublisher
{
    private static readonly Action<ILogger, Guid, Exception?> DeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3205, "BattleRushRealtimeDeliveryFailed"), "Battle Rush {BattleId} was persisted but its realtime update could not be delivered.");

    public async Task PublishBattleUpdatedAsync(BattleRushDto battle, CancellationToken cancellationToken)
    {
        try
        {
            var eventId = $"battle-rush:{battle.Id:N}:{battle.Status}:{battle.ChallengerCorrectAnswers}:{battle.OpponentCorrectAnswers}:{battle.ChallengerErrors}:{battle.OpponentErrors}:{battle.FinishedAtUtc?.UtcTicks}";
            var envelope = RealtimeEventEnvelope.Create("battle-rush.updated", eventId, battle, DateTimeOffset.UtcNow);
            await hub.Clients.Group(BattleRushHub.BattleGroup(battle.Id)).SendAsync("battle-rush.updated", envelope, cancellationToken);
        }
        catch (Exception exception) { DeliveryFailed(logger, battle.Id, exception); }
    }
}
