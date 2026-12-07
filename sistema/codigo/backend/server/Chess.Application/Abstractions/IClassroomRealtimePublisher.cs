using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IClassroomRealtimePublisher
{
    Task PublishMessageAsync(ClassroomMessageDto message, CancellationToken cancellationToken);
    Task PublishBoardUpdatedAsync(ClassroomBoardDto board, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken);
    Task PublishBoardAnnotationsUpdatedAsync(ClassroomBoardAnnotationsDto annotations, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken);
    Task PublishBoardSynchronizedAsync(ClassroomBoardSynchronizationDto synchronization, CancellationToken cancellationToken);
    Task PublishRecordingUpdatedAsync(ClassroomRecordingDto recording, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken);
    Task PublishSessionStatusUpdatedAsync(ClassroomSessionStatusChangedDto change, CancellationToken cancellationToken) => Task.CompletedTask;
    Task PublishTransmissionStatusUpdatedAsync(ClassroomTransmissionStatusChangedDto change, CancellationToken cancellationToken) => Task.CompletedTask;
    Task PublishCourseActivityVisibilityUpdatedAsync(CourseActivityVisibilityChangedDto change, CancellationToken cancellationToken) => Task.CompletedTask;
    Task PublishAssignmentCreatedAsync(ClassroomAssignmentCreatedDto assignment, CancellationToken cancellationToken) => Task.CompletedTask;
    Task PublishAssignmentAttemptSubmittedAsync(ClassroomAssignmentAttemptSubmittedDto attempt, CancellationToken cancellationToken) => Task.CompletedTask;
    Task PublishExerciseResultsAsync(ClassroomExerciseResultsDto results, CancellationToken cancellationToken) => Task.CompletedTask;
    Task PublishActivityRankingAsync(ClassroomActivityRankingDto results, CancellationToken cancellationToken) => Task.CompletedTask;
}
