namespace Chess.Application.Abstractions;

/// <summary>Removes a user's active private game SignalR memberships after session invalidation.</summary>
public interface IGameConnectionRevoker
{
    Task RevokeUserGameAccessAsync(Guid userId, CancellationToken cancellationToken);
}
