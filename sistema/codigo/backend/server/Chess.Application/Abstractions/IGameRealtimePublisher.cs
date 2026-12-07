using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IGameRealtimePublisher
{
    Task PublishUpdatedAsync(GameDto game, CancellationToken cancellationToken);
}
