using Chess.Application.Abstractions;

namespace Chess.Infrastructure.Integrations;

internal sealed class NullNotificationConnectionRevoker : INotificationConnectionRevoker
{
    public Task RevokeUserNotificationAccessAsync(Guid userId, CancellationToken cancellationToken) => Task.CompletedTask;
}
