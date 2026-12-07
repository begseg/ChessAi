using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.SignalR;

namespace Chess.Api.Hubs;

internal sealed class SignalRClassroomPublisher(IHubContext<ClassroomHub> hub, ILogger<SignalRClassroomPublisher> logger) : IClassroomRealtimePublisher
{
    private static readonly Action<ILogger, Guid, Exception?> DeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3202, "ClassroomRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} message was persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> BoardDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3203, "ClassroomBoardRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} board was persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> AnnotationDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3204, "ClassroomAnnotationRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} annotations were persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> RecordingDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3205, "ClassroomRecordingRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} recording was persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> ContentDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3206, "ClassroomContentRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} content visibility was persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> StatusDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3207, "ClassroomStatusRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} status was persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> TransmissionDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3208, "ClassroomTransmissionRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} transmission status was persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> BoardSynchronizationDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3209, "ClassroomBoardSynchronizationRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} manual board synchronization delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> AssignmentDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3210, "ClassroomAssignmentRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} assignment was persisted but realtime delivery failed.");
    private static readonly Action<ILogger, Guid, Exception?> ExerciseDeliveryFailed = LoggerMessage.Define<Guid>(LogLevel.Warning, new EventId(3211, "ClassroomExerciseRealtimeDeliveryFailed"), "Classroom {ClassroomSessionId} exercise update was persisted but realtime delivery failed.");
    public async Task PublishMessageAsync(ClassroomMessageDto message, CancellationToken cancellationToken)
    {
        try { var envelope = RealtimeEventEnvelope.Create("classroom.message", $"classroom:{message.ClassroomSessionId:N}:message:{message.Id:N}", message, message.SentAtUtc); await hub.Clients.Group(ClassroomHub.ClassroomGroup(message.ClassroomSessionId)).SendAsync("classroom.message", envelope, cancellationToken); }
        catch (Exception exception) { DeliveryFailed(logger, message.ClassroomSessionId, exception); }
    }

    public async Task PublishBoardUpdatedAsync(ClassroomBoardDto board, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken)
    {
        try { var envelope = RealtimeEventEnvelope.Create("classroom.board.updated", $"classroom:{board.ClassroomSessionId:N}:board:{board.Revision}", board, occurredAtUtc); await hub.Clients.Group(ClassroomHub.ClassroomGroup(board.ClassroomSessionId)).SendAsync("classroom.board.updated", envelope, cancellationToken); }
        catch (Exception exception) { BoardDeliveryFailed(logger, board.ClassroomSessionId, exception); }
    }

    public async Task PublishBoardAnnotationsUpdatedAsync(ClassroomBoardAnnotationsDto annotations, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken)
    {
        try { var envelope = RealtimeEventEnvelope.Create("classroom.board.annotations.updated", $"classroom:{annotations.ClassroomSessionId:N}:annotations:{annotations.Revision}", annotations, occurredAtUtc); await hub.Clients.Group(ClassroomHub.ClassroomGroup(annotations.ClassroomSessionId)).SendAsync("classroom.board.annotations.updated", envelope, cancellationToken); }
        catch (Exception exception) { AnnotationDeliveryFailed(logger, annotations.ClassroomSessionId, exception); }
    }

    public async Task PublishBoardSynchronizedAsync(ClassroomBoardSynchronizationDto synchronization, CancellationToken cancellationToken)
    {
        try
        {
            var classroomSessionId = synchronization.Board.ClassroomSessionId;
            var envelope = RealtimeEventEnvelope.Create(
                "classroom.board.synchronized",
                $"classroom:{classroomSessionId:N}:board-sync:{synchronization.SynchronizationId:N}",
                synchronization,
                synchronization.SynchronizedAtUtc);
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(classroomSessionId)).SendAsync("classroom.board.synchronized", envelope, cancellationToken);
        }
        catch (Exception exception) { BoardSynchronizationDeliveryFailed(logger, synchronization.Board.ClassroomSessionId, exception); }
    }

    public async Task PublishRecordingUpdatedAsync(ClassroomRecordingDto recording, DateTimeOffset occurredAtUtc, CancellationToken cancellationToken)
    {
        try { var envelope = RealtimeEventEnvelope.Create("classroom.recording.updated", $"classroom:{recording.ClassroomSessionId:N}:recording:{recording.Id:N}:{recording.Status}:{recording.FragmentCount}", recording, occurredAtUtc); await hub.Clients.Group(ClassroomHub.RecordingGroup(recording.ClassroomSessionId)).SendAsync("classroom.recording.updated", envelope, cancellationToken); }
        catch (Exception exception) { RecordingDeliveryFailed(logger, recording.ClassroomSessionId, exception); }
    }

    public async Task PublishSessionStatusUpdatedAsync(ClassroomSessionStatusChangedDto change, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("classroom.session.status.updated", $"classroom:{change.ClassroomSessionId:N}:status:{change.Status}:{change.ChangedAtUtc.UtcTicks}", change, change.ChangedAtUtc);
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(change.ClassroomSessionId)).SendAsync("classroom.session.status.updated", envelope, cancellationToken);
        }
        catch (Exception exception) { StatusDeliveryFailed(logger, change.ClassroomSessionId, exception); }
    }

    public async Task PublishTransmissionStatusUpdatedAsync(ClassroomTransmissionStatusChangedDto change, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("classroom.transmission.status.updated", $"classroom:{change.ClassroomSessionId:N}:transmission:{change.IsActive}:{change.ChangedAtUtc.UtcTicks}", change, change.ChangedAtUtc);
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(change.ClassroomSessionId)).SendAsync("classroom.transmission.status.updated", envelope, cancellationToken);
        }
        catch (Exception exception) { TransmissionDeliveryFailed(logger, change.ClassroomSessionId, exception); }
    }

    public async Task PublishCourseActivityVisibilityUpdatedAsync(CourseActivityVisibilityChangedDto change, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("classroom.content.visibility.updated", $"classroom:{change.ClassroomSessionId:N}:activity:{change.ActivityId:N}:visibility:{change.IsVisible}:{change.ChangedAtUtc.UtcTicks}", change, change.ChangedAtUtc);
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(change.ClassroomSessionId)).SendAsync("classroom.content.visibility.updated", envelope, cancellationToken);
        }
        catch (Exception exception) { ContentDeliveryFailed(logger, change.ClassroomSessionId, exception); }
    }

    public async Task PublishAssignmentCreatedAsync(ClassroomAssignmentCreatedDto assignment, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("classroom.assignment.created", $"classroom:{assignment.ClassroomSessionId:N}:assignment:{assignment.ClassroomAssignmentId:N}", assignment, assignment.CreatedAtUtc);
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(assignment.ClassroomSessionId)).SendAsync("classroom.assignment.created", envelope, cancellationToken);
        }
        catch (Exception exception) { AssignmentDeliveryFailed(logger, assignment.ClassroomSessionId, exception); }
    }

    public async Task PublishAssignmentAttemptSubmittedAsync(ClassroomAssignmentAttemptSubmittedDto attempt, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("classroom.assignment.attempt.submitted", $"classroom:{attempt.ClassroomSessionId:N}:assignment:{attempt.ClassroomAssignmentId:N}:student:{attempt.StudentUserId:N}:attempt:{attempt.AttemptNumber}", attempt, attempt.SubmittedAtUtc);
            await hub.Clients.Group(ClassroomHub.TeacherGroup(attempt.ClassroomSessionId)).SendAsync("classroom.assignment.attempt.submitted", envelope, cancellationToken);
        }
        catch (Exception exception) { ExerciseDeliveryFailed(logger, attempt.ClassroomSessionId, exception); }
    }

    public async Task PublishExerciseResultsAsync(ClassroomExerciseResultsDto results, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("classroom.exercise.results.published", $"classroom:{results.ClassroomSessionId:N}:exercise-results:{results.PublicationId:N}", results, results.PublishedAtUtc);
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(results.ClassroomSessionId)).SendAsync("classroom.exercise.results.published", envelope, cancellationToken);
        }
        catch (Exception exception) { ExerciseDeliveryFailed(logger, results.ClassroomSessionId, exception); }
    }

    public async Task PublishActivityRankingAsync(ClassroomActivityRankingDto results, CancellationToken cancellationToken)
    {
        try
        {
            var envelope = RealtimeEventEnvelope.Create("classroom.activity.results.published", $"classroom:{results.ClassroomSessionId:N}:activity:{results.CourseActivityId:N}:results:{results.PublicationId:N}", results, results.PublishedAtUtc);
            await hub.Clients.Group(ClassroomHub.ClassroomGroup(results.ClassroomSessionId)).SendAsync("classroom.activity.results.published", envelope, cancellationToken);
        }
        catch (Exception exception) { ExerciseDeliveryFailed(logger, results.ClassroomSessionId, exception); }
    }
}
