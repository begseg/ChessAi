using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class ClassroomExerciseResultPublicationTests
{
    [Fact]
    public void CreatesAnImmutablePublicationSnapshot()
    {
        var sessionId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var publishedAt = new DateTimeOffset(2026, 11, 21, 10, 0, 0, TimeSpan.Zero);
        var publication = ClassroomExerciseResultPublication.Create(sessionId, teacherId, publishedAt, "[]");
        Assert.Equal(sessionId, publication.ClassroomSessionId);
        Assert.Equal(teacherId, publication.PublishedByUserId);
        Assert.Equal(publishedAt, publication.PublishedAtUtc);
        Assert.Equal("[]", publication.ResultsJson);
    }

    [Fact]
    public void RejectsAnEmptySnapshot()
    {
        var error = Assert.Throws<DomainException>(() => ClassroomExerciseResultPublication.Create(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, " "));
        Assert.Equal("classroom_results.results_required", error.Code);
    }

    [Fact]
    public void CreatesAnActivityRankingSnapshotWithoutChangingExercisePublications()
    {
        var sessionId = Guid.NewGuid();
        var activityId = Guid.NewGuid();
        var teacherId = Guid.NewGuid();
        var publication = ClassroomExerciseResultPublication.CreateActivity(sessionId, activityId, "Homework", teacherId, DateTimeOffset.UtcNow, "[]");

        Assert.Equal(activityId, publication.CourseActivityId);
        Assert.Equal("homework", publication.ResultType);
        Assert.Equal(sessionId, publication.ClassroomSessionId);
        Assert.Equal(teacherId, publication.PublishedByUserId);
    }

    [Fact]
    public void RejectsAnActivitySnapshotWithoutActivityOrType()
    {
        Assert.Equal("classroom_results.activity_required", Assert.Throws<DomainException>(() => ClassroomExerciseResultPublication.CreateActivity(Guid.NewGuid(), Guid.Empty, "homework", Guid.NewGuid(), DateTimeOffset.UtcNow, "[]")).Code);
        Assert.Equal("classroom_results.activity_required", Assert.Throws<DomainException>(() => ClassroomExerciseResultPublication.CreateActivity(Guid.NewGuid(), Guid.NewGuid(), " ", Guid.NewGuid(), DateTimeOffset.UtcNow, "[]")).Code);
    }

    [Fact]
    public void RanksLikeLegacyByScoreCountFinishTimeAndName()
    {
        var early = new DateTimeOffset(2026, 11, 21, 9, 0, 0, TimeSpan.Zero);
        var late = early.AddMinutes(1);
        var ana = Guid.NewGuid();
        var bea = Guid.NewGuid();
        var zero = Guid.NewGuid();
        var ranking = ClassroomExerciseRanking.Calculate([
            new(ana, "Ana", [new(true, 50m, late), new(true, 50m, late)]),
            new(bea, "Bea", [new(true, 100m, early)]),
            new(zero, "Cero", [new(false, 999m, null)]),
        ]).ToArray();

        Assert.Equal(ana, ranking[0].StudentUserId);
        Assert.Equal(bea, ranking[1].StudentUserId);
        Assert.Equal(2, ranking[0].ExerciseCount);
        Assert.Equal(1, ranking[1].ExerciseCount);
        Assert.Equal(0m, ranking[2].Score);
        Assert.Collection(ranking,
            item => Assert.Equal(1, item.Rank),
            item => Assert.Equal(2, item.Rank),
            item => Assert.Equal(3, item.Rank));
    }
}
