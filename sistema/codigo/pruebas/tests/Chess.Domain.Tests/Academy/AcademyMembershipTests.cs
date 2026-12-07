using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class AcademyMembershipTests
{
    [Fact]
    public void Join_Leave_AndReactivate_PreserveMembershipHistory()
    {
        var joinedAt = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        var membership = AcademyMembership.Join(Guid.NewGuid(), Guid.NewGuid(), joinedAt);

        membership.Leave(joinedAt.AddHours(1));
        Assert.Equal(joinedAt.AddHours(1), membership.LeftAtUtc);

        membership.Reactivate(joinedAt.AddHours(2));
        Assert.Null(membership.LeftAtUtc);
        Assert.Equal(joinedAt.AddHours(2), membership.JoinedAtUtc);
    }

    [Fact]
    public void Join_RejectsMissingReferences()
    {
        var exception = Assert.Throws<DomainException>(() => AcademyMembership.Join(Guid.Empty, Guid.NewGuid(), DateTimeOffset.UtcNow));
        Assert.Equal("academy_membership.reference_required", exception.Code);
    }

    [Fact]
    public void TeacherAssignment_IsScopedToTheMembership_AndCanBeRevoked()
    {
        var now = new DateTimeOffset(2026, 11, 30, 15, 0, 0, TimeSpan.Zero);
        var membership = AcademyMembership.Join(Guid.NewGuid(), Guid.NewGuid(), now);

        membership.AssignTeacher(now.AddMinutes(1));
        Assert.True(membership.IsTeacher);
        Assert.Null(membership.LeftAtUtc);

        membership.RevokeTeacher();
        Assert.False(membership.IsTeacher);
        Assert.Null(membership.LeftAtUtc);
    }

    [Fact]
    public void AssignTeacher_ReactivatesAFormerMembership()
    {
        var now = new DateTimeOffset(2026, 11, 30, 15, 0, 0, TimeSpan.Zero);
        var membership = AcademyMembership.Join(Guid.NewGuid(), Guid.NewGuid(), now);
        membership.Leave(now.AddMinutes(1));

        membership.AssignTeacher(now.AddMinutes(2));

        Assert.True(membership.IsTeacher);
        Assert.Null(membership.LeftAtUtc);
        Assert.Equal(now.AddMinutes(2), membership.JoinedAtUtc);
    }
}
