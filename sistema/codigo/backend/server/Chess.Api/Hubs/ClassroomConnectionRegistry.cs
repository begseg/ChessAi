using System.Collections.Concurrent;

namespace Chess.Api.Hubs;

public sealed class ClassroomConnectionRegistry
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, byte>> connectionsByUser = new();
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> groupsByConnection = new();
    private readonly ConcurrentDictionary<Guid, long> generationsByUser = new();
    private readonly object presenceLock = new();
    private readonly Dictionary<string, HashSet<Guid>> presenceSessionsByConnection = [];
    private readonly Dictionary<Guid, Dictionary<Guid, HashSet<string>>> presenceConnectionsBySession = [];
    private readonly ConcurrentDictionary<Guid, ClassroomVideoPresentationState> videoPresentationBySession = new();
    private readonly ConcurrentDictionary<Guid, ClassroomBoardVisualState> boardVisualStateBySession = new();
    private readonly ConcurrentDictionary<Guid, ClassroomActivitySelectionState> activitySelectionBySession = new();
    private readonly ConcurrentDictionary<Guid, ClassroomBoardPresentationState> boardPresentationBySession = new();

    internal long CaptureGeneration(Guid userId) => generationsByUser.GetOrAdd(userId, 0);

    internal bool IsCurrent(Guid userId, long generation) => CaptureGeneration(userId) == generation;

    internal void TrackConnection(Guid userId, string connectionId) =>
        connectionsByUser.GetOrAdd(userId, _ => new ConcurrentDictionary<string, byte>())[connectionId] = 0;

    internal void TrackGroup(string connectionId, string groupName) =>
        groupsByConnection.GetOrAdd(connectionId, _ => new ConcurrentDictionary<string, byte>())[groupName] = 0;

    internal IReadOnlyCollection<Guid> ListJoinedClassrooms(string connectionId)
    {
        const string prefix = "classroom:";
        if (!groupsByConnection.TryGetValue(connectionId, out var groups)) return [];
        return groups.Keys
            .Where(group => group.StartsWith(prefix, StringComparison.Ordinal))
            .Select(group => Guid.TryParseExact(group[prefix.Length..], "N", out var sessionId) ? sessionId : Guid.Empty)
            .Where(sessionId => sessionId != Guid.Empty)
            .Distinct()
            .ToArray();
    }

    internal void UntrackGroup(string connectionId, string groupName)
    {
        if (groupsByConnection.TryGetValue(connectionId, out var groups))
        {
            groups.TryRemove(groupName, out _);
            if (groups.IsEmpty) groupsByConnection.TryRemove(connectionId, out _);
        }
    }

    internal IReadOnlyCollection<ClassroomParticipantPresenceChanged> UntrackConnection(Guid userId, string connectionId)
    {
        groupsByConnection.TryRemove(connectionId, out _);
        if (connectionsByUser.TryGetValue(userId, out var connections))
        {
            connections.TryRemove(connectionId, out _);
            if (connections.IsEmpty) connectionsByUser.TryRemove(userId, out _);
        }
        return RemoveConnectionPresence(userId, connectionId);
    }

    internal ClassroomConnectionInvalidation InvalidateAndTakeGroups(Guid userId)
    {
        generationsByUser.AddOrUpdate(userId, 1, (_, current) => checked(current + 1));
        if (!connectionsByUser.TryGetValue(userId, out var connections)) return new([], []);
        var memberships = new List<ClassroomConnectionGroup>();
        var presenceChanges = new List<ClassroomParticipantPresenceChanged>();
        foreach (var connectionId in connections.Keys)
        {
            if (groupsByConnection.TryGetValue(connectionId, out var groups))
            {
                foreach (var groupName in groups.Keys)
                {
                    if (groups.TryRemove(groupName, out _)) memberships.Add(new ClassroomConnectionGroup(connectionId, groupName));
                }
                if (groups.IsEmpty) groupsByConnection.TryRemove(connectionId, out _);
            }
            presenceChanges.AddRange(RemoveConnectionPresence(userId, connectionId));
        }
        return new(memberships, presenceChanges);
    }

    internal bool TrackPresence(Guid userId, string connectionId, Guid sessionId)
    {
        lock (presenceLock)
        {
            if (!presenceSessionsByConnection.TryGetValue(connectionId, out var sessions))
                presenceSessionsByConnection[connectionId] = sessions = [];
            sessions.Add(sessionId);

            if (!presenceConnectionsBySession.TryGetValue(sessionId, out var users))
                presenceConnectionsBySession[sessionId] = users = [];
            if (!users.TryGetValue(userId, out var connections))
                users[userId] = connections = [];
            var wasDisconnected = connections.Count == 0;
            connections.Add(connectionId);
            return wasDisconnected;
        }
    }

    internal bool UntrackPresence(Guid userId, string connectionId, Guid sessionId)
    {
        lock (presenceLock)
        {
            if (presenceSessionsByConnection.TryGetValue(connectionId, out var sessions))
            {
                sessions.Remove(sessionId);
                if (sessions.Count == 0) presenceSessionsByConnection.Remove(connectionId);
            }
            return RemovePresenceUnsafe(userId, connectionId, sessionId);
        }
    }

    internal IReadOnlyCollection<Guid> ListPresentStudents(Guid sessionId)
    {
        lock (presenceLock)
            return presenceConnectionsBySession.TryGetValue(sessionId, out var users)
                ? users.Where(item => item.Value.Count > 0).Select(item => item.Key).ToArray()
                : [];
    }

    internal ClassroomVideoPresentationState SetVideoPresentation(Guid sessionId, bool expanded) =>
        videoPresentationBySession.AddOrUpdate(
            sessionId,
            _ => new(sessionId, expanded, DateTimeOffset.UtcNow),
            (_, current) => current.Expanded == expanded ? current : new(sessionId, expanded, DateTimeOffset.UtcNow));

    internal ClassroomVideoPresentationState GetVideoPresentation(Guid sessionId) =>
        videoPresentationBySession.TryGetValue(sessionId, out var state)
            ? state
            : new(sessionId, false, DateTimeOffset.MinValue);

    internal ClassroomBoardVisualState SetBoardVisualState(Guid sessionId, bool flipped, bool fullScreen) =>
        boardVisualStateBySession.AddOrUpdate(
            sessionId,
            _ => new(sessionId, flipped, fullScreen, DateTimeOffset.UtcNow),
            (_, current) => current.Flipped == flipped && current.FullScreen == fullScreen
                ? current
                : new(sessionId, flipped, fullScreen, DateTimeOffset.UtcNow));

    internal ClassroomBoardVisualState GetBoardVisualState(Guid sessionId) =>
        boardVisualStateBySession.TryGetValue(sessionId, out var state)
            ? state
            : new(sessionId, false, false, DateTimeOffset.MinValue);

    internal ClassroomActivitySelectionState SetActivitySelection(Guid sessionId, Guid activityId, string activityType) =>
        activitySelectionBySession.AddOrUpdate(
            sessionId,
            _ => new(sessionId, activityId, activityType, DateTimeOffset.UtcNow),
            (_, current) => current.ActivityId == activityId && current.ActivityType == activityType
                ? current
                : new(sessionId, activityId, activityType, DateTimeOffset.UtcNow));

    internal ClassroomActivitySelectionState? GetActivitySelection(Guid sessionId) =>
        activitySelectionBySession.TryGetValue(sessionId, out var state) ? state : null;

    internal ClassroomBoardPresentationState SetBoardPresentation(
        Guid sessionId,
        string fen,
        string? pgn,
        long revision,
        string? lastMoveFrom,
        string? lastMoveTo)
    {
        var state = new ClassroomBoardPresentationState(
            sessionId,
            true,
            fen,
            pgn,
            revision,
            lastMoveFrom,
            lastMoveTo,
            DateTimeOffset.UtcNow);
        boardPresentationBySession[sessionId] = state;
        return state;
    }

    internal ClassroomBoardPresentationState? GetBoardPresentation(Guid sessionId) =>
        boardPresentationBySession.TryGetValue(sessionId, out var state) ? state : null;

    internal ClassroomBoardPresentationState ClearBoardPresentation(Guid sessionId)
    {
        boardPresentationBySession.TryRemove(sessionId, out _);
        return new(sessionId, false, "", null, 0, null, null, DateTimeOffset.UtcNow);
    }

    private ClassroomParticipantPresenceChanged[] RemoveConnectionPresence(Guid userId, string connectionId)
    {
        lock (presenceLock)
        {
            if (!presenceSessionsByConnection.Remove(connectionId, out var sessions)) return [];
            return sessions
                .Where(sessionId => RemovePresenceUnsafe(userId, connectionId, sessionId))
                .Select(sessionId => new ClassroomParticipantPresenceChanged(sessionId, userId, false, DateTimeOffset.UtcNow))
                .ToArray();
        }
    }

    private bool RemovePresenceUnsafe(Guid userId, string connectionId, Guid sessionId)
    {
        if (!presenceConnectionsBySession.TryGetValue(sessionId, out var users) ||
            !users.TryGetValue(userId, out var connections)) return false;
        connections.Remove(connectionId);
        if (connections.Count > 0) return false;
        users.Remove(userId);
        if (users.Count == 0) presenceConnectionsBySession.Remove(sessionId);
        return true;
    }
}

internal sealed record ClassroomConnectionGroup(string ConnectionId, string GroupName);
internal sealed record ClassroomConnectionInvalidation(IReadOnlyCollection<ClassroomConnectionGroup> Groups, IReadOnlyCollection<ClassroomParticipantPresenceChanged> PresenceChanges);
