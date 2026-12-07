using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class LearningContentProgressTests
{
    [Fact]
    public void Complete_ValidReferences_PreservesStudentSheetAndTimestamp()
    {
        var student = Guid.NewGuid();
        var sheet = Guid.NewGuid();
        var completedAt = DateTimeOffset.UtcNow;

        var progress = LearningContentProgress.Complete(student, sheet, completedAt);

        Assert.Equal(student, progress.StudentUserId);
        Assert.Equal(sheet, progress.CourseSheetId);
        Assert.Equal(completedAt, progress.CompletedAtUtc);
    }

    [Fact]
    public void Complete_MissingReference_Throws()
    {
        Assert.Throws<DomainException>(() => LearningContentProgress.Complete(Guid.Empty, Guid.NewGuid(), DateTimeOffset.UtcNow));
    }
}
