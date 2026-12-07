namespace Chess.Domain.Academy;

public enum ClassroomArrivalStatus
{
    OnTime,
    Late
}

public static class ClassroomAttendanceTiming
{
    public const int GraceMinutes = 5;

    public static int ArrivalMinutes(DateTimeOffset startsAtUtc, DateTimeOffset joinedAtUtc)
    {
        var startTicks = startsAtUtc.UtcDateTime.Ticks;
        var joinedTicks = joinedAtUtc.UtcDateTime.Ticks;
        var startMinute = startTicks - startTicks % TimeSpan.TicksPerMinute;
        var joinedMinute = joinedTicks - joinedTicks % TimeSpan.TicksPerMinute;
        return checked((int)((joinedMinute - startMinute) / TimeSpan.TicksPerMinute));
    }

    public static ClassroomArrivalStatus Classify(DateTimeOffset startsAtUtc, DateTimeOffset joinedAtUtc) =>
        ArrivalMinutes(startsAtUtc, joinedAtUtc) > GraceMinutes
            ? ClassroomArrivalStatus.Late
            : ClassroomArrivalStatus.OnTime;
}
