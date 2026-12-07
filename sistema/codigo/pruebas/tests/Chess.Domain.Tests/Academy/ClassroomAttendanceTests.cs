using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class ClassroomAttendanceTests
{
    [Fact]
    public void JoinAndLeave_PreservesAttendanceWindow()
    {
        var joined = DateTimeOffset.UtcNow;
        var attendance = ClassroomAttendance.Join(Guid.NewGuid(), Guid.NewGuid(), joined);
        attendance.Leave(joined.AddMinutes(30));
        Assert.Equal(joined, attendance.JoinedAtUtc);
        Assert.Equal(joined.AddMinutes(30), attendance.LeftAtUtc);
    }

    [Fact]
    public void LeaveBeforeJoin_Throws()
    {
        var joined = DateTimeOffset.UtcNow;
        var attendance = ClassroomAttendance.Join(Guid.NewGuid(), Guid.NewGuid(), joined);
        Assert.Throws<DomainException>(() => attendance.Leave(joined.AddMinutes(-1)));
    }
}
