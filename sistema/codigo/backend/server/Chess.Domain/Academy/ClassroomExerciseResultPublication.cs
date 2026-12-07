using Chess.Domain.Common;

namespace Chess.Domain.Academy;

public sealed class ClassroomExerciseResultPublication
{
    private ClassroomExerciseResultPublication() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClassroomSessionId { get; private set; }
    public Guid? CourseActivityId { get; private set; }
    public string ResultType { get; private set; } = "exercise";
    public Guid PublishedByUserId { get; private set; }
    public DateTimeOffset PublishedAtUtc { get; private set; }
    public string ResultsJson { get; private set; } = "[]";

    public static ClassroomExerciseResultPublication Create(Guid classroomSessionId, Guid publishedByUserId, DateTimeOffset publishedAtUtc, string resultsJson)
    {
        if (classroomSessionId == Guid.Empty || publishedByUserId == Guid.Empty)
            throw new DomainException("classroom_results.reference_required", "Classroom and publisher are required.");
        if (string.IsNullOrWhiteSpace(resultsJson))
            throw new DomainException("classroom_results.results_required", "Exercise results are required.");
        return new ClassroomExerciseResultPublication
        {
            ClassroomSessionId = classroomSessionId,
            PublishedByUserId = publishedByUserId,
            PublishedAtUtc = publishedAtUtc,
            ResultsJson = resultsJson
        };
    }

    public static ClassroomExerciseResultPublication CreateActivity(Guid classroomSessionId, Guid courseActivityId, string resultType, Guid publishedByUserId, DateTimeOffset publishedAtUtc, string resultsJson)
    {
        if (courseActivityId == Guid.Empty || string.IsNullOrWhiteSpace(resultType))
            throw new DomainException("classroom_results.activity_required", "Activity and result type are required.");
        var publication = Create(classroomSessionId, publishedByUserId, publishedAtUtc, resultsJson);
        publication.CourseActivityId = courseActivityId;
        publication.ResultType = resultType.Trim().ToLowerInvariant();
        return publication;
    }
}
