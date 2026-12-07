using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface ITrainingRealtimePublisher
{
    Task PublishBattleUpdatedAsync(BattleRushDto battle, CancellationToken cancellationToken);
}
