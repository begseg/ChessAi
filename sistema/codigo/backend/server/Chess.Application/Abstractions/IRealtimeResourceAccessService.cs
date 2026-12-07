namespace Chess.Application.Abstractions;

public enum ClassroomRealtimeAccessFailure
{
    None,
    ClassroomNotOpen,
    AccessDenied
}

public sealed record ClassroomRealtimeAccessResult(bool Allowed, ClassroomRealtimeAccessFailure Failure);

/// <summary>Authorizes realtime resource membership without making transports depend on persistence.</summary>
public interface IRealtimeResourceAccessService
{
    Task<bool> HasActiveSessionAsync(Guid userId, long sessionVersion, CancellationToken cancellationToken);
    Task<ClassroomRealtimeAccessResult> AuthorizeClassroomAsync(Guid classroomSessionId, Guid userId, bool recording, CancellationToken cancellationToken);
    Task<bool> IsAssignedClassroomTeacherAsync(Guid classroomSessionId, Guid userId, CancellationToken cancellationToken);
    Task<bool> HasActiveClassroomAttendanceAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken cancellationToken);
    Task<bool> HasLiveBattleRushAccessAsync(Guid battleId, Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Guid>> ListPublicTournamentIdsForGameAsync(Guid gameId, CancellationToken cancellationToken);
}
