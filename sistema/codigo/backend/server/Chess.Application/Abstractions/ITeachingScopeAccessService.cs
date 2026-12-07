namespace Chess.Application.Abstractions;

/// <summary>
/// Authoritative scope for the teaching workspace. A Teacher role enables the
/// workspace; legacy academy-scoped teacher assignments remain valid only for
/// their own academy. Neither grants access to another teacher's session.
/// </summary>
public interface ITeachingScopeAccessService
{
    Task<bool> IsAssignedToCourseAsync(Guid courseId, Guid teacherUserId, CancellationToken ct);
    Task<bool> IsAssignedToOfferingAsync(Guid offeringId, Guid teacherUserId, CancellationToken ct);
    Task<bool> CanTeachSessionAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct);
    Task EnsureCanTeachSessionAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct);
}
