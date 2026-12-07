using Chess.Application.Abstractions;
using Chess.Domain.Academy;
using Chess.Domain.Identity;
using Chess.Domain.Training;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class RealtimeResourceAccessService(ChessDbContext db, IAcademyScopeAccessService academyAccess, ITeachingScopeAccessService teachingAccess) : IRealtimeResourceAccessService
{
    public Task<bool> HasActiveSessionAsync(Guid userId, long sessionVersion, CancellationToken cancellationToken) =>
        db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive && user.SessionVersion == sessionVersion, cancellationToken);

    public async Task<ClassroomRealtimeAccessResult> AuthorizeClassroomAsync(Guid classroomSessionId, Guid userId, bool recording, CancellationToken cancellationToken)
    {
        var session = await db.ClassroomSessions.AsNoTracking().SingleOrDefaultAsync(item => item.Id == classroomSessionId, cancellationToken);
        if (session is null) return new(false, recording ? ClassroomRealtimeAccessFailure.AccessDenied : ClassroomRealtimeAccessFailure.ClassroomNotOpen);
        if (!recording && session.Status != ClassroomStatus.Open) return new(false, ClassroomRealtimeAccessFailure.ClassroomNotOpen);

        var roles = await db.UserRoles.AsNoTracking().Where(item => item.UserId == userId).Select(item => item.Role).ToArrayAsync(cancellationToken);
        var isTeacher = await teachingAccess.CanTeachSessionAsync(classroomSessionId, userId, cancellationToken);
        var isOwner = await academyAccess.CanManageAcademyAsync(session.AcademyId, userId, cancellationToken);
        var isAdministrator = roles.Contains(SystemRole.Administrator);
        if (recording) return new(isTeacher || isOwner || isAdministrator, ClassroomRealtimeAccessFailure.AccessDenied);

        var isStudent = await db.Enrollments.AsNoTracking().AnyAsync(item => item.OfferingId == session.OfferingId && item.StudentUserId == userId && item.Status == EnrollmentStatus.Active, cancellationToken);
        return new(isTeacher || isStudent || isOwner || isAdministrator, ClassroomRealtimeAccessFailure.AccessDenied);
    }

    public async Task<bool> IsAssignedClassroomTeacherAsync(Guid classroomSessionId, Guid userId, CancellationToken cancellationToken)
    {
        var isOpen = await db.ClassroomSessions.AsNoTracking().AnyAsync(
            session => session.Id == classroomSessionId && session.Status == ClassroomStatus.Open,
            cancellationToken);
        return isOpen && await teachingAccess.CanTeachSessionAsync(classroomSessionId, userId, cancellationToken);
    }

    public Task<bool> HasActiveClassroomAttendanceAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken cancellationToken) =>
        db.ClassroomAttendances.AsNoTracking().AnyAsync(item =>
            item.ClassroomSessionId == classroomSessionId &&
            item.StudentUserId == studentUserId &&
            item.JoinedAtUtc != null &&
            item.LeftAtUtc == null,
            cancellationToken);

    public Task<bool> HasLiveBattleRushAccessAsync(Guid battleId, Guid userId, CancellationToken cancellationToken) =>
        db.BattleRushes.AsNoTracking().AnyAsync(item =>
            item.Id == battleId &&
            (item.Status == BattleRushStatus.Pending || item.Status == BattleRushStatus.Running) &&
            (item.ChallengerUserId == userId || item.OpponentUserId == userId), cancellationToken);

    public async Task<IReadOnlyCollection<Guid>> ListPublicTournamentIdsForGameAsync(Guid gameId, CancellationToken cancellationToken) =>
        await (from pairing in db.TournamentPairings.AsNoTracking()
               join tournament in db.Tournaments.AsNoTracking() on pairing.TournamentId equals tournament.Id
               where pairing.GameId == gameId && tournament.Visibility == "Public"
               select tournament.Id).ToArrayAsync(cancellationToken);
}
