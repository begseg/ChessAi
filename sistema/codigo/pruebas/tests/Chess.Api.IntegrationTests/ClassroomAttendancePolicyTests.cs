using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Infrastructure.Integrations;
using Microsoft.Extensions.Options;

namespace Chess.Api.IntegrationTests;

public sealed class ClassroomAttendancePolicyTests
{
    [Fact]
    public void AttendanceWindow_AdmitsTheConfiguredToleranceAndRejectsOutOfRangeJoins()
    {
        var policy = new ClassroomAttendancePolicy(Options.Create(new ClassroomAttendanceOptions
        {
            EarlyJoinMinutes = 15,
            LateJoinGraceMinutes = 15,
            LateArrivalMinutes = 5
        }));
        var startsAt = new DateTimeOffset(2026, 11, 10, 10, 0, 0, TimeSpan.Zero);
        var session = ClassroomSession.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), startsAt, startsAt.AddHours(1), "meet.jit.si");

        policy.EnsureCanJoin(session, startsAt.AddMinutes(-15));
        policy.EnsureCanJoin(session, startsAt.AddHours(1).AddMinutes(15));
        Assert.Equal(startsAt.AddMinutes(5), policy.LateAfter(session));
        Assert.Throws<DomainException>(() => policy.EnsureCanJoin(session, startsAt.AddMinutes(-16)));
        Assert.Throws<DomainException>(() => policy.EnsureCanJoin(session, startsAt.AddHours(1).AddMinutes(16)));
    }
}
