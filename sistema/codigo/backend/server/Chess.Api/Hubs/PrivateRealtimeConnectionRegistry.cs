using System.Collections.Concurrent;

namespace Chess.Api.Hubs;

public abstract class PrivateRealtimeConnectionRegistry
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> connectionsByUser = new();
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> groupsByConnection = new();
    private readonly ConcurrentDictionary<Guid, long> generationsByUser = new();

    internal long CaptureGeneration(Guid userId) => generationsByUser.GetOrAdd(userId, 0);
    internal bool IsCurrent(Guid userId, long generation) => CaptureGeneration(userId) == generation;
    internal void TrackConnection(Guid userId, string connectionId) => connectionsByUser.GetOrAdd(userId, _ => new ConcurrentDictionary<string, byte>())[connectionId] = 0;
    internal void TrackGroup(string connectionId, string groupName) => groupsByConnection.GetOrAdd(connectionId, _ => new ConcurrentDictionary<string, byte>())[groupName] = 0;
    internal void UntrackGroup(string connectionId, string groupName)
    {
        if (!groupsByConnection.TryGetValue(connectionId, out var groups)) return;
        groups.TryRemove(groupName, out _);
        if (groups.IsEmpty) groupsByConnection.TryRemove(connectionId, out _);
    }
    internal void UntrackConnection(Guid userId, string connectionId)
    {
        groupsByConnection.TryRemove(connectionId, out _);
        if (!connectionsByUser.TryGetValue(userId, out var connections)) return;
        connections.TryRemove(connectionId, out _);
        if (connections.IsEmpty) connectionsByUser.TryRemove(userId, out _);
    }
    internal bool HasConnection(Guid userId) => connectionsByUser.TryGetValue(userId, out var connections) && !connections.IsEmpty;
    internal bool HasGroup(Guid userId, string groupName) =>
        connectionsByUser.TryGetValue(userId, out var connections) &&
        connections.Keys.Any(connectionId =>
            groupsByConnection.TryGetValue(connectionId, out var groups) && groups.ContainsKey(groupName));
    internal IReadOnlyCollection<Guid> ConnectedUserIds => connectionsByUser.Where(pair => !pair.Value.IsEmpty).Select(pair => pair.Key).ToArray();
    internal IReadOnlyCollection<PrivateRealtimeConnectionGroup> InvalidateAndTakeGroups(Guid userId)
    {
        generationsByUser.AddOrUpdate(userId, 1, (_, current) => checked(current + 1));
        if (!connectionsByUser.TryGetValue(userId, out var connections)) return [];
        var memberships = new List<PrivateRealtimeConnectionGroup>();
        foreach (var connectionId in connections.Keys)
        {
            if (!groupsByConnection.TryGetValue(connectionId, out var groups)) continue;
            foreach (var groupName in groups.Keys)
                if (groups.TryRemove(groupName, out _)) memberships.Add(new PrivateRealtimeConnectionGroup(connectionId, groupName));
            if (groups.IsEmpty) groupsByConnection.TryRemove(connectionId, out _);
        }
        return memberships;
    }
}

public sealed class GameConnectionRegistry : PrivateRealtimeConnectionRegistry;
public sealed class BattleRushConnectionRegistry : PrivateRealtimeConnectionRegistry;
internal sealed record PrivateRealtimeConnectionGroup(string ConnectionId, string GroupName);
