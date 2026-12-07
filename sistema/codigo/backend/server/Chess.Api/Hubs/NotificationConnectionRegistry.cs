using System.Collections.Concurrent;

namespace Chess.Api.Hubs;

public sealed class NotificationConnectionRegistry
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> connectionsByUser = new();
    private readonly ConcurrentDictionary<Guid, long> generationsByUser = new();

    internal long CaptureGeneration(Guid userId) => generationsByUser.GetOrAdd(userId, 0);

    internal bool IsCurrent(Guid userId, long generation) => CaptureGeneration(userId) == generation;

    internal void Track(Guid userId, string connectionId) =>
        connectionsByUser.GetOrAdd(userId, _ => new ConcurrentDictionary<string, byte>())[connectionId] = 0;

    internal void Untrack(Guid userId, string connectionId)
    {
        if (!connectionsByUser.TryGetValue(userId, out var connections)) return;
        connections.TryRemove(connectionId, out _);
        if (connections.IsEmpty) connectionsByUser.TryRemove(userId, out _);
    }

    internal IReadOnlyCollection<string> InvalidateAndTakeConnections(Guid userId)
    {
        generationsByUser.AddOrUpdate(userId, 1, (_, current) => checked(current + 1));
        return connectionsByUser.TryGetValue(userId, out var connections) ? connections.Keys.ToArray() : [];
    }
}
