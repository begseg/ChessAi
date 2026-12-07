using Chess.Domain.Academy;
using Chess.Domain.Common;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Integrations;

/// <summary>Server-authoritative timing rules for student classroom attendance.</summary>
public sealed class ClassroomAttendanceOptions
{
    public const string SectionName = "ClassroomAttendance";
    public int EarlyJoinMinutes { get; init; } = 15;
    public int LateJoinGraceMinutes { get; init; } = 15;
    public int LateArrivalMinutes { get; init; } = ClassroomAttendanceTiming.GraceMinutes;
}

public sealed class ClassroomAttendanceOptionsValidator : IValidateOptions<ClassroomAttendanceOptions>
{
    public ValidateOptionsResult Validate(string? name, ClassroomAttendanceOptions options) =>
        options.EarlyJoinMinutes is < 0 or > 60 || options.LateJoinGraceMinutes is < 0 or > 120 || options.LateArrivalMinutes is < 0 or > 120
            ? ValidateOptionsResult.Fail("ClassroomAttendance timing values must be between the supported limits.")
            : ValidateOptionsResult.Success;
}

public sealed class ClassroomAttendancePolicy(IOptions<ClassroomAttendanceOptions> options)
{
    private readonly ClassroomAttendanceOptions values = options.Value;

    public DateTimeOffset JoinAvailableFrom(ClassroomSession session) => session.StartsAtUtc.AddMinutes(-values.EarlyJoinMinutes);
    public DateTimeOffset JoinAvailableUntil(ClassroomSession session) => session.EndsAtUtc.AddMinutes(values.LateJoinGraceMinutes);
    public DateTimeOffset LateAfter(ClassroomSession session) => session.StartsAtUtc.AddMinutes(values.LateArrivalMinutes);

    public void EnsureCanJoin(ClassroomSession session, DateTimeOffset now)
    {
        if (now < JoinAvailableFrom(session) || now > JoinAvailableUntil(session))
            throw new DomainException("learning.classroom_join_window_closed", "The classroom attendance window is closed.");
    }
}
