namespace Chess.Application.Abstractions;

/// <summary>Removes a user's active subscriptions to private classroom SignalR groups after an identity change.</summary>
public interface IClassroomConnectionRevoker
{
    Task RevokeUserClassroomAccessAsync(Guid userId, CancellationToken cancellationToken);
}
