using Chess.Application.Abstractions;
using Chess.Application.Authorization;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

/// <summary>
/// Resolves teacher assignment through the offering, which is the durable
/// parent of a course and the source used when classroom sessions are created.
/// </summary>
internal sealed class TeachingScopeAccessService(ChessDbContext db) : ITeachingScopeAccessService
{
    public Task<bool> IsAssignedToCourseAsync(Guid courseId, Guid teacherUserId, CancellationToken ct) =>
        db.CourseOfferings.AsNoTracking().AnyAsync(item => item.CourseId == courseId && item.TeacherUserId == teacherUserId, ct);

    public Task<bool> IsAssignedToOfferingAsync(Guid offeringId, Guid teacherUserId, CancellationToken ct) =>
        db.CourseOfferings.AsNoTracking().AnyAsync(item => item.Id == offeringId && item.TeacherUserId == teacherUserId, ct);

    public async Task<bool> CanTeachSessionAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var roles = await db.UserRoles.AsNoTracking().Where(item => item.UserId == teacherUserId).Select(item => item.Role).ToArrayAsync(ct);
        var assignment = await (from session in db.ClassroomSessions.AsNoTracking()
                                join offering in db.CourseOfferings.AsNoTracking() on session.OfferingId equals offering.Id
                                where session.Id == sessionId && session.TeacherUserId == teacherUserId && offering.TeacherUserId == teacherUserId
                                select new { offering.AcademyId }).SingleOrDefaultAsync(ct);
        if (assignment is null) return false;
        if (BackofficePermissionMatrix.Allows(roles, BackofficeResource.Teaching, BackofficeAction.Operate)) return true;

        // Compatibilidad para asignaciones creadas antes de que la academia
        // otorgara automáticamente el rol global Teacher.
        return await db.Academies.AsNoTracking().AnyAsync(
                   academy => academy.Id == assignment.AcademyId && academy.OwnerUserId == teacherUserId, ct)
            || await db.AcademyMemberships.AsNoTracking().AnyAsync(
                   membership => membership.AcademyId == assignment.AcademyId
                       && membership.UserId == teacherUserId
                       && membership.IsTeacher
                       && membership.LeftAtUtc == null, ct);
    }

    public async Task EnsureCanTeachSessionAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        if (!await CanTeachSessionAsync(sessionId, teacherUserId, ct))
            throw new DomainException("teaching.session_not_found", "Classroom session was not found.");
    }
}
