using Chess.Domain.Backoffice;
using Chess.Domain.Common;

namespace Chess.Domain.Tests;

public sealed class StudyGuestTests
{
    [Fact]
    public void RevokeAndRestorePreserveTheSameDurableGuestRelationship()
    {
        var guest = StudyGuest.Create(Guid.NewGuid(), Guid.NewGuid(), StudyGuestRole.Reader, DateTimeOffset.UtcNow);

        guest.Revoke(DateTimeOffset.UtcNow);
        Assert.False(guest.IsActive);
        Assert.NotNull(guest.RevokedAtUtc);

        guest.Restore(StudyGuestRole.Editor);
        Assert.True(guest.IsActive);
        Assert.Equal(StudyGuestRole.Editor, guest.Role);
        Assert.Null(guest.RevokedAtUtc);
    }

    [Fact]
    public void RequiresBothStudyAndGuestReferences()
    {
        Assert.Throws<DomainException>(() => StudyGuest.Create(Guid.Empty, Guid.NewGuid(), StudyGuestRole.Reader, DateTimeOffset.UtcNow));
        Assert.Throws<DomainException>(() => StudyGuest.Create(Guid.NewGuid(), Guid.Empty, StudyGuestRole.Reader, DateTimeOffset.UtcNow));
    }
}
