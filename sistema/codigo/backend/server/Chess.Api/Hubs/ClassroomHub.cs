using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

[Authorize]
public sealed class ClassroomHub(IRealtimeResourceAccessService access, IClassroomModerationService moderation, ClassroomConnectionRegistry connections) : Hub
{
    public static string ClassroomGroup(Guid sessionId) => $"classroom:{sessionId:N}";
    public static string TeacherGroup(Guid sessionId) => $"classroom-teacher:{sessionId:N}";
    public static string RecordingGroup(Guid sessionId) => $"classroom-recording:{sessionId:N}";

    public override async Task OnConnectedAsync()
    {
        var userId = await ActiveActorAsync("Invalid classroom session.");
        connections.TrackConnection(userId, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var subject = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (Guid.TryParse(subject, out var userId))
        {
            var joinedClassrooms = connections.ListJoinedClassrooms(Context.ConnectionId);
            foreach (var change in connections.UntrackConnection(userId, Context.ConnectionId))
            {
                await Clients.Group(ClassroomGroup(change.ClassroomSessionId)).SendAsync("classroom.participant.presence.updated", change);
            }
            foreach (var classroomSessionId in joinedClassrooms)
                await DeactivateMicrophoneIfAssignedAsync(classroomSessionId, userId);
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinClassroom(Guid sessionId)
    {
        var generation = connections.CaptureGeneration(await ActiveActorAsync("Invalid classroom session."));
        var userId = await ActiveActorAsync("Invalid classroom session.");
        var result = await access.AuthorizeClassroomAsync(sessionId, userId, recording: false, cancellationToken: Context.ConnectionAborted);
        if (!result.Allowed) throw new HubException(result.Failure == ClassroomRealtimeAccessFailure.ClassroomNotOpen ? "The classroom is not open." : "Classroom access denied.");
        await JoinGroupAsync(userId, generation, ClassroomGroup(sessionId));
        if (await access.IsAssignedClassroomTeacherAsync(sessionId, userId, Context.ConnectionAborted))
            await JoinGroupAsync(userId, generation, TeacherGroup(sessionId));
    }

    public async Task JoinRecording(Guid sessionId)
    {
        var generation = connections.CaptureGeneration(await ActiveActorAsync("Invalid classroom recording."));
        var userId = await ActiveActorAsync("Invalid classroom recording.");
        var result = await access.AuthorizeClassroomAsync(sessionId, userId, recording: true, cancellationToken: Context.ConnectionAborted);
        if (!result.Allowed) throw new HubException("Classroom recording access denied.");
        await JoinGroupAsync(userId, generation, RecordingGroup(sessionId));
    }

    public async Task EnterClassroomPresence(Guid sessionId)
    {
        var userId = await AuthorizeAsync(sessionId, recording: false, "Classroom presence denied.");
        if (!await access.HasActiveClassroomAttendanceAsync(sessionId, userId, Context.ConnectionAborted))
            throw new HubException("Classroom attendance is required.");
        if (!connections.TrackPresence(userId, Context.ConnectionId, sessionId)) return;
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.participant.presence.updated",
            new ClassroomParticipantPresenceChanged(sessionId, userId, true, DateTimeOffset.UtcNow),
            Context.ConnectionAborted);
    }

    public async Task LeaveClassroomPresence(Guid sessionId)
    {
        var userId = await AuthorizeAsync(sessionId, recording: false, "Classroom presence denied.");
        if (!connections.UntrackPresence(userId, Context.ConnectionId, sessionId)) return;
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.participant.presence.updated",
            new ClassroomParticipantPresenceChanged(sessionId, userId, false, DateTimeOffset.UtcNow),
            Context.ConnectionAborted);
        await DeactivateMicrophoneIfAssignedAsync(sessionId, userId);
    }

    public async Task<IReadOnlyCollection<Guid>> GetClassroomParticipantPresence(Guid sessionId)
    {
        _ = await AuthorizeAsync(sessionId, recording: true, "Classroom presence access denied.");
        return connections.ListPresentStudents(sessionId);
    }

    public async Task RaiseHand(Guid sessionId)
    {
        var userId = await AuthorizeAsync(sessionId, recording: false, "Classroom participation denied.");
        var snapshot = await moderation.RaiseHandAsync(sessionId, userId, Context.ConnectionAborted);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.hand.raised",
            new ClassroomHandRaised(sessionId, userId, snapshot.UpdatedAtUtc ?? DateTimeOffset.UtcNow),
            Context.ConnectionAborted);
        await PublishModerationSnapshotAsync(snapshot, Context.ConnectionAborted);
    }

    public async Task<ClassroomModerationSnapshot> ClearRaisedHand(Guid sessionId, Guid studentUserId)
    {
        _ = await AuthorizeAsync(sessionId, recording: true, "Classroom moderation denied.");
        var snapshot = await moderation.ClearRaisedHandAsync(sessionId, studentUserId, Context.ConnectionAborted);
        await PublishModerationSnapshotAsync(snapshot, Context.ConnectionAborted);
        return snapshot;
    }

    public async Task<ClassroomStarGranted> GrantClassroomStar(Guid sessionId, Guid studentUserId)
    {
        _ = await AuthorizeAsync(sessionId, recording: true, "Classroom recognition denied.");
        if (!await access.HasActiveClassroomAttendanceAsync(sessionId, studentUserId, Context.ConnectionAborted))
            throw new HubException("The selected student is not attending this classroom.");
        var granted = new ClassroomStarGranted(sessionId, studentUserId, DateTimeOffset.UtcNow);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.star.granted",
            granted,
            Context.ConnectionAborted);
        return granted;
    }

    public async Task<ClassroomMicrophoneAssignment> SetMicrophoneParticipant(Guid sessionId, Guid studentUserId, bool enabled)
    {
        _ = await AuthorizeAsync(sessionId, recording: true, "Classroom moderation denied.");
        if (enabled && !await access.HasActiveClassroomAttendanceAsync(sessionId, studentUserId, Context.ConnectionAborted))
            throw new HubException("The selected student is not attending this classroom.");
        var change = await moderation.SetMicrophoneParticipantAsync(sessionId, studentUserId, enabled, Context.ConnectionAborted);
        var assignment = ToAssignment(change.Snapshot);
        if (change.PreviousStudentUserId is { } previousStudentUserId && previousStudentUserId != assignment.StudentUserId)
            await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
                "classroom.microphone.invitation",
                new ClassroomMicrophoneInvitation(sessionId, previousStudentUserId, false),
                Context.ConnectionAborted);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.microphone.invitation",
            new ClassroomMicrophoneInvitation(sessionId, studentUserId, assignment.StudentUserId == studentUserId),
            Context.ConnectionAborted);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.microphone.assignment.updated",
            assignment,
            Context.ConnectionAborted);
        await PublishModerationSnapshotAsync(change.Snapshot, Context.ConnectionAborted);
        return assignment;
    }

    public async Task<ClassroomMicrophoneAssignment> GetClassroomMicrophoneAssignment(Guid sessionId)
    {
        _ = await AuthorizeAsync(sessionId, recording: false, "Classroom microphone access denied.");
        return ToAssignment(await moderation.GetSnapshotAsync(sessionId, Context.ConnectionAborted));
    }

    public async Task<ClassroomModerationSnapshot> GetClassroomModerationSnapshot(Guid sessionId)
    {
        _ = await AuthorizeAsync(sessionId, recording: false, "Classroom moderation access denied.");
        return await moderation.GetSnapshotAsync(sessionId, Context.ConnectionAborted);
    }

    public async Task ReportMicrophoneState(Guid sessionId, bool enabled)
    {
        var userId = await AuthorizeAsync(sessionId, recording: false, "Classroom participation denied.");
        var snapshot = await moderation.SetMicrophoneActiveAsync(sessionId, userId, enabled, Context.ConnectionAborted);
        var assignment = ToAssignment(snapshot);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.microphone.state",
            new ClassroomMicrophoneState(sessionId, userId, enabled),
            Context.ConnectionAborted);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.microphone.assignment.updated",
            assignment,
            Context.ConnectionAborted);
        await PublishModerationSnapshotAsync(snapshot, Context.ConnectionAborted);
    }

    public async Task<ClassroomVideoPresentationState> SetClassroomVideoPresentation(Guid sessionId, bool expanded)
    {
        var userId = await ActiveActorAsync("Classroom presentation denied.");
        if (!await access.IsAssignedClassroomTeacherAsync(sessionId, userId, Context.ConnectionAborted))
            throw new HubException("Classroom presentation can only be controlled by the assigned teacher.");
        var state = connections.SetVideoPresentation(sessionId, expanded);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.video.presentation.updated",
            state,
            Context.ConnectionAborted);
        return state;
    }

    public async Task<ClassroomVideoPresentationState> GetClassroomVideoPresentation(Guid sessionId)
    {
        _ = await AuthorizeAsync(sessionId, recording: false, "Classroom presentation access denied.");
        return connections.GetVideoPresentation(sessionId);
    }

    public async Task<ClassroomBoardVisualState> SetClassroomBoardVisualState(Guid sessionId, bool flipped, bool fullScreen)
    {
        var userId = await ActiveActorAsync("Classroom board presentation denied.");
        if (!await access.IsAssignedClassroomTeacherAsync(sessionId, userId, Context.ConnectionAborted))
            throw new HubException("Classroom board presentation can only be controlled by the assigned teacher.");
        var state = connections.SetBoardVisualState(sessionId, flipped, fullScreen);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.board.visual.updated",
            state,
            Context.ConnectionAborted);
        return state;
    }

    public async Task<ClassroomBoardVisualState> GetClassroomBoardVisualState(Guid sessionId)
    {
        _ = await AuthorizeAsync(sessionId, recording: false, "Classroom board presentation access denied.");
        return connections.GetBoardVisualState(sessionId);
    }

    public async Task<ClassroomActivitySelectionState> SetClassroomActivitySelection(Guid sessionId, Guid activityId, string activityType)
    {
        var userId = await ActiveActorAsync("Classroom activity selection denied.");
        if (!await access.IsAssignedClassroomTeacherAsync(sessionId, userId, Context.ConnectionAborted))
            throw new HubException("Classroom activity can only be selected by the assigned teacher.");
        var state = connections.SetActivitySelection(sessionId, activityId, activityType.Trim().ToLowerInvariant());
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.activity.selected",
            state,
            Context.ConnectionAborted);
        return state;
    }

    public async Task<ClassroomActivitySelectionState?> GetClassroomActivitySelection(Guid sessionId)
    {
        _ = await AuthorizeAsync(sessionId, recording: false, "Classroom activity selection access denied.");
        return connections.GetActivitySelection(sessionId);
    }

    public async Task<ClassroomBoardPresentationState> SetClassroomBoardPresentation(
        Guid sessionId,
        string fen,
        string? pgn,
        long revision,
        string? lastMoveFrom,
        string? lastMoveTo)
    {
        var userId = await ActiveActorAsync("Classroom board presentation denied.");
        if (!await access.IsAssignedClassroomTeacherAsync(sessionId, userId, Context.ConnectionAborted))
            throw new HubException("Classroom board presentation can only be controlled by the assigned teacher.");
        fen = fen?.Trim() ?? "";
        if (fen.Length is < 7 or > 200) throw new HubException("Invalid classroom board position.");
        if (pgn?.Length > 100_000) throw new HubException("Classroom board presentation is too large.");
        if (revision < 0 || !IsSquareOrEmpty(lastMoveFrom) || !IsSquareOrEmpty(lastMoveTo))
            throw new HubException("Invalid classroom board presentation.");
        var state = connections.SetBoardPresentation(sessionId, fen, pgn, revision, lastMoveFrom, lastMoveTo);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.board.presentation.updated",
            state,
            Context.ConnectionAborted);
        return state;
    }

    public async Task<ClassroomBoardPresentationState> ClearClassroomBoardPresentation(Guid sessionId)
    {
        var userId = await ActiveActorAsync("Classroom board presentation denied.");
        if (!await access.IsAssignedClassroomTeacherAsync(sessionId, userId, Context.ConnectionAborted))
            throw new HubException("Classroom board presentation can only be controlled by the assigned teacher.");
        var state = connections.ClearBoardPresentation(sessionId);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.board.presentation.updated",
            state,
            Context.ConnectionAborted);
        return state;
    }

    public async Task<ClassroomBoardPresentationState?> GetClassroomBoardPresentation(Guid sessionId)
    {
        _ = await AuthorizeAsync(sessionId, recording: false, "Classroom board presentation access denied.");
        return connections.GetBoardPresentation(sessionId);
    }

    private static bool IsSquareOrEmpty(string? square) =>
        string.IsNullOrEmpty(square) ||
        (square.Length == 2 && square[0] is >= 'a' and <= 'h' && square[1] is >= '1' and <= '8');

    private async Task<Guid> ActiveActorAsync(string invalidMessage)
    {
        var subject = Context.User?.FindFirstValue(JwtRegisteredClaimNames.Sub);
        var sessionVersion = Context.User?.FindFirstValue("session_version");
        if (!Guid.TryParse(subject, out var userId) || !long.TryParse(sessionVersion, out var tokenSessionVersion)) throw new HubException(invalidMessage);
        if (!await access.HasActiveSessionAsync(userId, tokenSessionVersion, Context.ConnectionAborted)) throw new HubException("Classroom access denied.");
        return userId;
    }

    private async Task DeactivateMicrophoneIfAssignedAsync(Guid sessionId, Guid studentUserId)
    {
        var snapshot = await moderation.DeactivateMicrophoneAsync(sessionId, studentUserId, CancellationToken.None);
        if (snapshot.MicrophoneStudentUserId != studentUserId) return;
        var assignment = ToAssignment(snapshot);
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.microphone.state",
            new ClassroomMicrophoneState(sessionId, studentUserId, false));
        await Clients.Group(ClassroomGroup(sessionId)).SendAsync(
            "classroom.microphone.assignment.updated",
            assignment);
        await PublishModerationSnapshotAsync(snapshot, CancellationToken.None);
    }

    private Task PublishModerationSnapshotAsync(ClassroomModerationSnapshot snapshot, CancellationToken cancellationToken) =>
        Clients.Group(ClassroomGroup(snapshot.ClassroomSessionId)).SendAsync("classroom.moderation.snapshot.updated", snapshot, cancellationToken);

    private static ClassroomMicrophoneAssignment ToAssignment(ClassroomModerationSnapshot snapshot) =>
        new(snapshot.ClassroomSessionId, snapshot.MicrophoneStudentUserId, snapshot.MicrophoneEnabled);

    private async Task<Guid> AuthorizeAsync(Guid sessionId, bool recording, string deniedMessage)
    {
        var userId = await ActiveActorAsync(deniedMessage);
        var result = await access.AuthorizeClassroomAsync(sessionId, userId, recording, Context.ConnectionAborted);
        if (!result.Allowed) throw new HubException(deniedMessage);
        return userId;
    }

    private async Task JoinGroupAsync(Guid userId, long generation, string groupName)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
        connections.TrackGroup(Context.ConnectionId, groupName);
        if (connections.IsCurrent(userId, generation)) return;
        connections.UntrackGroup(Context.ConnectionId, groupName);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName, Context.ConnectionAborted);
        throw new HubException("Classroom access denied.");
    }
}

public sealed record ClassroomHandRaised(Guid ClassroomSessionId, Guid StudentUserId, DateTimeOffset RaisedAtUtc);
public sealed record ClassroomStarGranted(Guid ClassroomSessionId, Guid StudentUserId, DateTimeOffset GrantedAtUtc);
public sealed record ClassroomMicrophoneInvitation(Guid ClassroomSessionId, Guid StudentUserId, bool Enabled);
public sealed record ClassroomMicrophoneState(Guid ClassroomSessionId, Guid StudentUserId, bool Enabled);
public sealed record ClassroomMicrophoneAssignment(Guid ClassroomSessionId, Guid? StudentUserId, bool Enabled);
public sealed record ClassroomParticipantPresenceChanged(Guid ClassroomSessionId, Guid StudentUserId, bool Connected, DateTimeOffset ChangedAtUtc);
public sealed record ClassroomVideoPresentationState(Guid ClassroomSessionId, bool Expanded, DateTimeOffset ChangedAtUtc);
public sealed record ClassroomBoardVisualState(Guid ClassroomSessionId, bool Flipped, bool FullScreen, DateTimeOffset ChangedAtUtc);
public sealed record ClassroomActivitySelectionState(Guid ClassroomSessionId, Guid ActivityId, string ActivityType, DateTimeOffset ChangedAtUtc);
public sealed record ClassroomBoardPresentationState(Guid ClassroomSessionId, bool Active, string Fen, string? Pgn, long Revision, string? LastMoveFrom, string? LastMoveTo, DateTimeOffset ChangedAtUtc);
