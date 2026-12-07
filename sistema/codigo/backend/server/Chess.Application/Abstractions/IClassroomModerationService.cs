namespace Chess.Application.Abstractions;

public interface IClassroomModerationService
{
    Task<ClassroomModerationSnapshot> GetSnapshotAsync(Guid classroomSessionId, CancellationToken cancellationToken);
    Task<ClassroomModerationSnapshot> RaiseHandAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken cancellationToken);
    Task<ClassroomModerationSnapshot> ClearRaisedHandAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken cancellationToken);
    Task<ClassroomModerationAssignmentChange> SetMicrophoneParticipantAsync(Guid classroomSessionId, Guid studentUserId, bool enabled, CancellationToken cancellationToken);
    Task<ClassroomModerationSnapshot> SetMicrophoneActiveAsync(Guid classroomSessionId, Guid studentUserId, bool enabled, CancellationToken cancellationToken);
    Task<ClassroomModerationSnapshot> DeactivateMicrophoneAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken cancellationToken);
}

public sealed record ClassroomModerationSnapshot(
    Guid ClassroomSessionId,
    IReadOnlyCollection<Guid> RaisedStudentUserIds,
    Guid? MicrophoneStudentUserId,
    bool MicrophoneEnabled,
    DateTimeOffset? UpdatedAtUtc);

public sealed record ClassroomModerationAssignmentChange(
    Guid? PreviousStudentUserId,
    ClassroomModerationSnapshot Snapshot);
