namespace Chess.Application.Abstractions;

/// <summary>Removes a user's active private Battle Rush SignalR memberships after session invalidation.</summary>
public interface IBattleRushConnectionRevoker
{
    Task RevokeUserBattleRushAccessAsync(Guid userId, CancellationToken cancellationToken);
}
