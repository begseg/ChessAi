using Chess.Domain.Academy;

namespace Chess.Domain.Tests.Academy;

public sealed class ClassroomAttendanceTimingTests
{
    [Fact]
    public void ClassifiesTheLegacyFiveMinuteBoundaryUsingSqlDatediffSemantics()
    {
        var startsAt = new DateTimeOffset(2026, 11, 10, 10, 0, 59, TimeSpan.Zero);
        var onTime = new DateTimeOffset(2026, 11, 10, 10, 5, 59, TimeSpan.Zero);
        var late = new DateTimeOffset(2026, 11, 10, 10, 6, 0, TimeSpan.Zero);

        Assert.Equal(5, ClassroomAttendanceTiming.ArrivalMinutes(startsAt, onTime));
        Assert.Equal(ClassroomArrivalStatus.OnTime, ClassroomAttendanceTiming.Classify(startsAt, onTime));
        Assert.Equal(6, ClassroomAttendanceTiming.ArrivalMinutes(startsAt, late));
        Assert.Equal(ClassroomArrivalStatus.Late, ClassroomAttendanceTiming.Classify(startsAt, late));
    }

    [Fact]
    public void EarlyArrivalRemainsOnTimeAndPreservesItsSignedMinuteDifference()
    {
        var startsAt = new DateTimeOffset(2026, 11, 10, 10, 0, 0, TimeSpan.Zero);
        var joinedAt = new DateTimeOffset(2026, 11, 10, 9, 50, 0, TimeSpan.Zero);

        Assert.Equal(-10, ClassroomAttendanceTiming.ArrivalMinutes(startsAt, joinedAt));
        Assert.Equal(ClassroomArrivalStatus.OnTime, ClassroomAttendanceTiming.Classify(startsAt, joinedAt));
    }
}
