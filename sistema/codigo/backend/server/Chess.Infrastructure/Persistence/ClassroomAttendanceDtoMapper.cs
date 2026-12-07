using Chess.Contracts.V1;
using Chess.Domain.Academy;

namespace Chess.Infrastructure.Persistence;

internal static class ClassroomAttendanceDtoMapper
{
    public static ClassroomAttendanceDto Map(
        ClassroomAttendance attendance,
        DateTimeOffset startsAtUtc,
        string studentName,
        string studentEmail,
        bool isNewRegistration = false)
    {
        int? arrivalMinutes = attendance.JoinedAtUtc.HasValue
            ? ClassroomAttendanceTiming.ArrivalMinutes(startsAtUtc, attendance.JoinedAtUtc.Value)
            : null;
        var arrivalStatus = attendance.JoinedAtUtc.HasValue
            ? ClassroomAttendanceTiming.Classify(startsAtUtc, attendance.JoinedAtUtc.Value).ToString()
            : "Absent";
        return new ClassroomAttendanceDto(
            attendance.Id,
            attendance.ClassroomSessionId,
            attendance.StudentUserId,
            studentName,
            studentEmail,
            attendance.JoinedAtUtc,
            attendance.LeftAtUtc,
            arrivalMinutes,
            arrivalStatus,
            isNewRegistration);
    }
}
