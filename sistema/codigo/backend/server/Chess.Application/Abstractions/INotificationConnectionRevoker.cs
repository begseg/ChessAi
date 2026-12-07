namespace Chess.Application.Abstractions;

/// <summary>Removes a deactivated account's active private notification subscriptions.</summary>
public interface INotificationConnectionRevoker
{
    Task RevokeUserNotificationAccessAsync(Guid userId, CancellationToken cancellationToken);
}
