using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRTournamentChatPublisher(IHubContext<TournamentChatHub> hub, ILogger<SignalRTournamentChatPublisher> logger) : ITournamentChatRealtimePublisher
{
    private static readonly Action<ILogger, Guid, Exception?> DeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3251, "TournamentChatRealtimeDeliveryFailed"), "Tournament chat message {MessageId} was persisted but its realtime notification could not be delivered.");
    public async Task PublishAsync(TournamentChatMessageDto message, string change, CancellationToken cancellationToken)
    {
        try
        {
            var payload = new TournamentChatChangeDto(message.TournamentId, message.Id, change);
            var envelope = RealtimeEventEnvelope.Create("tournament.chat_changed", $"tournament:{message.TournamentId:N}:chat:{message.Id:N}:{change}", payload, DateTimeOffset.UtcNow);
            await hub.Clients.Group(TournamentChatHub.TournamentGroup(message.TournamentId)).SendAsync("tournament.chat_changed", envelope, cancellationToken);
        }
        catch (Exception exception) { DeliveryFailed(logger, message.Id, exception); }
    }
}
