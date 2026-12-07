using Chess.Application.Abstractions;

namespace Chess.Infrastructure.Integrations;

internal sealed class NullBattleRushConnectionRevoker : IBattleRushConnectionRevoker
{
    public Task RevokeUserBattleRushAccessAsync(Guid userId, CancellationToken cancellationToken) => Task.CompletedTask;
}
