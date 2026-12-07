using Chess.Application.Abstractions;

namespace Chess.Infrastructure.Integrations;

internal sealed class NullGameConnectionRevoker : IGameConnectionRevoker
{
    public Task RevokeUserGameAccessAsync(Guid userId, CancellationToken cancellationToken) => Task.CompletedTask;
}
