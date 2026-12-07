using Chess.Application.Abstractions;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class ClassroomModerationService(ChessDbContext db, IClock clock) : IClassroomModerationService
{
    public async Task<ClassroomModerationSnapshot> GetSnapshotAsync(Guid classroomSessionId, CancellationToken ct)
    {
        await EnsureOpenSessionAsync(classroomSessionId, ct);
        return await SnapshotAsync(classroomSessionId, ct);
    }

    public async Task<ClassroomModerationSnapshot> RaiseHandAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        await EnsureOpenSessionAsync(classroomSessionId, ct);
        var attendance = await ActiveAttendanceAsync(classroomSessionId, studentUserId, ct);
        attendance.RaiseHand(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return await SnapshotAsync(classroomSessionId, ct);
    }

    public async Task<ClassroomModerationSnapshot> ClearRaisedHandAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        await EnsureOpenSessionAsync(classroomSessionId, ct);
        var attendance = await ActiveAttendanceAsync(classroomSessionId, studentUserId, ct);
        attendance.ClearRaisedHand(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return await SnapshotAsync(classroomSessionId, ct);
    }

    public async Task<ClassroomModerationAssignmentChange> SetMicrophoneParticipantAsync(Guid classroomSessionId, Guid studentUserId, bool enabled, CancellationToken ct)
    {
        await EnsureOpenSessionAsync(classroomSessionId, ct);
        var rows = await db.ClassroomAttendances
            .Where(item => item.ClassroomSessionId == classroomSessionId && item.JoinedAtUtc != null && item.LeftAtUtc == null)
            .ToListAsync(ct);
        var selected = rows.SingleOrDefault(item => item.StudentUserId == studentUserId)
            ?? throw new DomainException("classroom.attendance_required", "The selected student is not attending this classroom.");
        var previous = rows.SingleOrDefault(item => item.IsMicrophoneAuthorized)?.StudentUserId;
        var now = clock.UtcNow;
        foreach (var row in rows.Where(item => item.IsMicrophoneAuthorized && (!enabled || item.StudentUserId != studentUserId)))
            row.ClearModeration(now);
        selected.AuthorizeMicrophone(enabled, now);
        if (!enabled) selected.ClearRaisedHand(now);
        await db.SaveChangesAsync(ct);
        return new(previous, await SnapshotAsync(classroomSessionId, ct));
    }

    public async Task<ClassroomModerationSnapshot> SetMicrophoneActiveAsync(Guid classroomSessionId, Guid studentUserId, bool enabled, CancellationToken ct)
    {
        await EnsureOpenSessionAsync(classroomSessionId, ct);
        var attendance = await ActiveAttendanceAsync(classroomSessionId, studentUserId, ct);
        attendance.SetMicrophoneActive(enabled, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return await SnapshotAsync(classroomSessionId, ct);
    }

    public async Task<ClassroomModerationSnapshot> DeactivateMicrophoneAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        var attendance = await db.ClassroomAttendances.SingleOrDefaultAsync(
            item => item.ClassroomSessionId == classroomSessionId && item.StudentUserId == studentUserId,
            ct);
        if (attendance is null || !attendance.IsMicrophoneActive) return await SnapshotAsync(classroomSessionId, ct);
        attendance.SetMicrophoneActive(false, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return await SnapshotAsync(classroomSessionId, ct);
    }

    private async Task<ClassroomAttendance> ActiveAttendanceAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct) =>
        await db.ClassroomAttendances.SingleOrDefaultAsync(
            item => item.ClassroomSessionId == classroomSessionId && item.StudentUserId == studentUserId && item.JoinedAtUtc != null && item.LeftAtUtc == null,
            ct) ?? throw new DomainException("classroom.attendance_required", "Active classroom attendance is required.");

    private async Task EnsureOpenSessionAsync(Guid classroomSessionId, CancellationToken ct)
    {
        var open = await db.ClassroomSessions.AsNoTracking().AnyAsync(item => item.Id == classroomSessionId && item.Status == ClassroomStatus.Open, ct);
        if (!open) throw new DomainException("classroom.not_open", "The classroom is not open.");
    }

    private async Task<ClassroomModerationSnapshot> SnapshotAsync(Guid classroomSessionId, CancellationToken ct)
    {
        var rows = await db.ClassroomAttendances.AsNoTracking()
            .Where(item => item.ClassroomSessionId == classroomSessionId)
            .Select(item => new { item.StudentUserId, item.HandRaisedAtUtc, item.IsMicrophoneAuthorized, item.IsMicrophoneActive, item.ModerationUpdatedAtUtc })
            .ToListAsync(ct);
        var microphone = rows.SingleOrDefault(item => item.IsMicrophoneAuthorized);
        return new(
            classroomSessionId,
            rows.Where(item => item.HandRaisedAtUtc != null).OrderBy(item => item.HandRaisedAtUtc).Select(item => item.StudentUserId).ToArray(),
            microphone?.StudentUserId,
            microphone?.IsMicrophoneActive == true,
            rows.Max(item => item.ModerationUpdatedAtUtc));
    }
}
