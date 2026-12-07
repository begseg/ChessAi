using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, Authorize, Route("api/v1/teaching")]
public sealed class TeachingController(ITeachingService service, ClassroomChatAttachmentStorage chatAttachments, CourseHomeworkFileStorage homeworkFiles) : ControllerBase
{
    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
    [HttpGet("mine")] public Task<IReadOnlyCollection<TeacherClassroomSessionDto>> Mine(CancellationToken ct) => service.ListMineAsync(Actor(), ct);
    [HttpGet("groups")] public Task<IReadOnlyCollection<TeacherCourseGroupDto>> Groups(CancellationToken ct) => service.ListGroupsAsync(Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/content")] public Task<IReadOnlyCollection<CourseContentModuleDto>> Content(Guid sessionId, CancellationToken ct) => service.GetSessionCourseContentAsync(sessionId, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/evaluations/{activityId:guid}/results")] public Task<TeacherEvaluationResultsDto> EvaluationResults(Guid sessionId, Guid activityId, CancellationToken ct) => service.GetEvaluationResultsAsync(sessionId, activityId, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/homework/{activityId:guid}/results")] public Task<TeacherHomeworkResultsDto> HomeworkResults(Guid sessionId, Guid activityId, CancellationToken ct) => service.GetHomeworkResultsAsync(sessionId, activityId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/content/modules")] public Task<IReadOnlyCollection<CourseContentModuleDto>> CreateModule(Guid sessionId, CreateCourseModuleRequest request, CancellationToken ct) => service.CreateSessionCourseModuleAsync(sessionId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/content/modules/{moduleId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateModule(Guid sessionId, Guid moduleId, UpdateCourseModuleRequest request, CancellationToken ct) => service.UpdateSessionCourseModuleAsync(sessionId, moduleId, request, Actor(), ct);
    [HttpDelete("sessions/{sessionId:guid}/content/modules/{moduleId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteModule(Guid sessionId, Guid moduleId, CancellationToken ct) => service.DeleteSessionCourseModuleAsync(sessionId, moduleId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/content/modules/{moduleId:guid}/categories")] public Task<IReadOnlyCollection<CourseContentModuleDto>> CreateCategory(Guid sessionId, Guid moduleId, CreateCourseCategoryRequest request, CancellationToken ct) => service.CreateSessionCourseCategoryAsync(sessionId, moduleId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/content/categories/{categoryId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateCategory(Guid sessionId, Guid categoryId, UpdateCourseCategoryRequest request, CancellationToken ct) => service.UpdateSessionCourseCategoryAsync(sessionId, categoryId, request, Actor(), ct);
    [HttpDelete("sessions/{sessionId:guid}/content/categories/{categoryId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteCategory(Guid sessionId, Guid categoryId, CancellationToken ct) => service.DeleteSessionCourseCategoryAsync(sessionId, categoryId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/content/categories/{categoryId:guid}/activities")] public Task<IReadOnlyCollection<CourseContentModuleDto>> CreateActivity(Guid sessionId, Guid categoryId, CreateCourseActivityRequest request, CancellationToken ct) => service.CreateSessionCourseActivityAsync(sessionId, categoryId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/content/activities/{activityId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateActivity(Guid sessionId, Guid activityId, UpdateCourseActivityRequest request, CancellationToken ct) => service.UpdateSessionCourseActivityAsync(sessionId, activityId, request, Actor(), ct);
    [HttpDelete("sessions/{sessionId:guid}/content/activities/{activityId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteActivity(Guid sessionId, Guid activityId, CancellationToken ct) => service.DeleteSessionCourseActivityAsync(sessionId, activityId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/content/activities/{activityId:guid}/sheets")] public Task<IReadOnlyCollection<CourseContentModuleDto>> CreateSheet(Guid sessionId, Guid activityId, CreateCourseSheetRequest request, CancellationToken ct) => service.CreateSessionCourseSheetAsync(sessionId, activityId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateSheet(Guid sessionId, Guid sheetId, UpdateCourseSheetRequest request, CancellationToken ct) => service.UpdateSessionCourseSheetAsync(sessionId, sheetId, request, Actor(), ct);
    [HttpDelete("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteSheet(Guid sessionId, Guid sheetId, CancellationToken ct) => service.DeleteSessionCourseSheetAsync(sessionId, sheetId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}/material")]
    public async Task<CourseMaterialAttachmentDto> AttachMaterial(Guid sessionId, Guid sheetId, [FromForm] HomeworkUploadRequest request, CancellationToken ct)
    {
        var file = await homeworkFiles.SaveMaterialAsync(sheetId, request.File, ct);
        try { return await service.AttachSessionCourseSheetMaterialAsync(sessionId, sheetId, new AttachCourseMaterialRequest(file.Key, file.FileName, file.ContentType, file.Size), Actor(), ct); }
        catch { homeworkFiles.Delete(file.Key); throw; }
    }
    [HttpGet("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}/material")]
    public async Task<IActionResult> DownloadMaterial(Guid sessionId, Guid sheetId, CancellationToken ct)
    {
        var reference = await service.GetSessionCourseMaterialFileAsync(sessionId, sheetId, Actor(), ct);
        var file = homeworkFiles.Open(reference.FileKey, reference.FileName, reference.ContentType);
        return File(file.Stream, file.ContentType, file.FileName, enableRangeProcessing: true);
    }
    [HttpGet("sessions/{sessionId:guid}/homework/{sheetId:guid}/submissions")] public Task<IReadOnlyCollection<TeacherHomeworkSubmissionDto>> HomeworkSubmissions(Guid sessionId, Guid sheetId, CancellationToken ct) => service.ListHomeworkSubmissionsAsync(sessionId, sheetId, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/homework/submissions/{submissionId:guid}/file")]
    public async Task<IActionResult> DownloadHomeworkSubmission(Guid sessionId, Guid submissionId, CancellationToken ct)
    {
        var reference = await service.GetHomeworkSubmissionFileAsync(sessionId, submissionId, Actor(), ct);
        var file = homeworkFiles.Open(reference.FileKey, reference.FileName, reference.ContentType);
        return File(file.Stream, file.ContentType, file.FileName, enableRangeProcessing: true);
    }
    [HttpPut("sessions/{sessionId:guid}/homework/submissions/{submissionId:guid}/review")] public Task<TeacherHomeworkSubmissionDto> ReviewHomework(Guid sessionId, Guid submissionId, ReviewHomeworkRequest request, CancellationToken ct) => service.ReviewHomeworkSubmissionAsync(sessionId, submissionId, request, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}/options")] public Task<IReadOnlyCollection<CourseContentModuleDto>> CreateSheetOption(Guid sessionId, Guid sheetId, CreateCourseSheetOptionRequest request, CancellationToken ct) => service.CreateSessionCourseSheetOptionAsync(sessionId, sheetId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}/options/{optionId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateSheetOption(Guid sessionId, Guid sheetId, Guid optionId, UpdateCourseSheetOptionRequest request, CancellationToken ct) => service.UpdateSessionCourseSheetOptionAsync(sessionId, sheetId, optionId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}/options/order")] public Task<IReadOnlyCollection<CourseContentModuleDto>> ReorderSheetOptions(Guid sessionId, Guid sheetId, ReorderCourseSheetOptionsRequest request, CancellationToken ct) => service.ReorderSessionCourseSheetOptionsAsync(sessionId, sheetId, request, Actor(), ct);
    [HttpDelete("sessions/{sessionId:guid}/content/sheets/{sheetId:guid}/options/{optionId:guid}")] public Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteSheetOption(Guid sessionId, Guid sheetId, Guid optionId, CancellationToken ct) => service.DeleteSessionCourseSheetOptionAsync(sessionId, sheetId, optionId, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/activities/{activityId:guid}/visibility")] public Task<CourseActivityDto> SetActivityVisibility(Guid sessionId, Guid activityId, UpdateCourseActivityVisibilityRequest request, CancellationToken ct) => service.SetCourseActivityVisibilityAsync(sessionId, activityId, request, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/open")] public Task<TeacherClassroomSessionDto> Open(Guid sessionId, CancellationToken ct) => service.ChangeSessionStatusAsync(sessionId, true, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/close")] public Task<TeacherClassroomSessionDto> Close(Guid sessionId, CancellationToken ct) => service.ChangeSessionStatusAsync(sessionId, false, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/transmission/start")] public Task<TeacherClassroomSessionDto> StartTransmission(Guid sessionId, CancellationToken ct) => service.ChangeTransmissionStatusAsync(sessionId, true, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/transmission/end")] public Task<TeacherClassroomSessionDto> EndTransmission(Guid sessionId, CancellationToken ct) => service.ChangeTransmissionStatusAsync(sessionId, false, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/board")] public Task<ClassroomBoardDto> Board(Guid sessionId, CancellationToken ct) => service.GetClassroomBoardAsync(sessionId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/board/synchronize")] public Task<ClassroomBoardSynchronizationDto> SynchronizeBoard(Guid sessionId, CancellationToken ct) => service.SynchronizeClassroomBoardAsync(sessionId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/board/moves")] public Task<ClassroomBoardDto> MoveBoard(Guid sessionId, MakeClassroomBoardMoveRequest request, CancellationToken ct) => service.MakeClassroomBoardMoveAsync(sessionId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/board/controllers")] public Task<ClassroomBoardDto> AssignBoardController(Guid sessionId, AssignClassroomBoardControllerRequest request, CancellationToken ct) => service.AssignClassroomBoardControllerAsync(sessionId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/board/fen")] public Task<ClassroomBoardDto> LoadBoardFen(Guid sessionId, LoadClassroomBoardFenRequest request, CancellationToken ct) => service.LoadClassroomBoardFenAsync(sessionId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/board/pgn")] public Task<ClassroomBoardDto> LoadBoardPgn(Guid sessionId, LoadClassroomBoardPgnRequest request, CancellationToken ct) => service.LoadClassroomBoardPgnAsync(sessionId, request, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/board/pgn/selection")] public Task<ClassroomBoardDto> SelectBoardPgnNode(Guid sessionId, SelectClassroomBoardPgnNodeRequest request, CancellationToken ct) => service.SelectClassroomBoardPgnNodeAsync(sessionId, request, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/board/annotations")] public Task<ClassroomBoardAnnotationsDto> BoardAnnotations(Guid sessionId, CancellationToken ct) => service.GetClassroomBoardAnnotationsAsync(sessionId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/board/annotations")] public Task<ClassroomBoardAnnotationsDto> CreateBoardAnnotation(Guid sessionId, CreateClassroomBoardAnnotationRequest request, CancellationToken ct) => service.CreateClassroomBoardAnnotationAsync(sessionId, request, Actor(), ct);
    [HttpDelete("sessions/{sessionId:guid}/board/annotations/{annotationId:guid}")] public Task<ClassroomBoardAnnotationsDto> DeleteBoardAnnotation(Guid sessionId, Guid annotationId, [FromQuery] long expectedRevision, CancellationToken ct) => service.DeleteClassroomBoardAnnotationAsync(sessionId, annotationId, expectedRevision, Actor(), ct);
    [HttpDelete("sessions/{sessionId:guid}/board/annotations")] public Task<ClassroomBoardAnnotationsDto> ClearBoardAnnotations(Guid sessionId, [FromQuery] long expectedRevision, CancellationToken ct) => service.ClearClassroomBoardAnnotationsAsync(sessionId, expectedRevision, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/students")] public Task<IReadOnlyCollection<TeacherEnrollmentDto>> Students(Guid sessionId, CancellationToken ct) => service.ListSessionStudentsAsync(sessionId, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/attendance")] public Task<IReadOnlyCollection<ClassroomAttendanceDto>> Attendance(Guid sessionId, CancellationToken ct) => service.ListAttendanceAsync(sessionId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/attendance/{studentUserId:guid}")] public Task<ClassroomAttendanceDto> RegisterAttendance(Guid sessionId, Guid studentUserId, CancellationToken ct) => service.RegisterAttendanceAsync(sessionId, studentUserId, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/messages")] public Task<IReadOnlyCollection<ClassroomMessageDto>> Messages(Guid sessionId, CancellationToken ct) => service.ListMessagesAsync(sessionId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/messages")]
    public Task<ClassroomMessageDto> SendMessage(Guid sessionId, SendClassroomMessageRequest request, CancellationToken ct)
    {
        if (HasAttachmentReference(request) && !chatAttachments.MatchesForSender(sessionId, Actor(), request.AttachmentKey, request.AttachmentFileName, request.AttachmentContentType)) throw new BadHttpRequestException("Managed chat attachment was not found.");
        return service.SendMessageAsync(sessionId, request, Actor(), ct);
    }
    private static bool HasAttachmentReference(SendClassroomMessageRequest request) => !string.IsNullOrWhiteSpace(request.AttachmentKey) || !string.IsNullOrWhiteSpace(request.AttachmentFileName) || !string.IsNullOrWhiteSpace(request.AttachmentContentType);
    [HttpGet("sessions/{sessionId:guid}/assignments")] public Task<IReadOnlyCollection<ClassroomAssignmentDto>> Assignments(Guid sessionId, CancellationToken ct) => service.ListAssignmentsAsync(sessionId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/exercise-results/publish")] public Task<ClassroomExerciseResultsDto> PublishExerciseResults(Guid sessionId, CancellationToken ct) => service.PublishExerciseResultsAsync(sessionId, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/activities/{activityId:guid}/results/publish")] public Task<ClassroomActivityRankingDto> PublishActivityRanking(Guid sessionId, Guid activityId, CancellationToken ct) => service.PublishActivityRankingAsync(sessionId, activityId, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/available-puzzle-topics")] public Task<IReadOnlyCollection<TeacherPuzzleTopicDto>> AvailablePuzzleTopics(Guid sessionId, [FromQuery] string difficulty, CancellationToken ct) => service.ListAvailablePuzzleTopicsAsync(sessionId, difficulty, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/available-puzzles")] public Task<IReadOnlyCollection<TeacherPuzzleDto>> AvailablePuzzles(Guid sessionId, [FromQuery] Guid topicId, [FromQuery] string difficulty, CancellationToken ct) => service.ListAvailablePuzzlesAsync(sessionId, topicId, difficulty, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/assignments")] public Task<ClassroomAssignmentDto> CreateAssignment(Guid sessionId, CreateClassroomAssignmentRequest request, CancellationToken ct) => service.CreateAssignmentAsync(sessionId, request, Actor(), ct);
    [HttpPost("sessions/{sessionId:guid}/assignments/pgn")] public Task<ClassroomAssignmentDto> CreatePgnAssignment(Guid sessionId, CreateClassroomPgnAssignmentRequest request, CancellationToken ct) => service.CreatePgnAssignmentAsync(sessionId, request, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/assignments/{assignmentId:guid}/attempts")] public Task<IReadOnlyCollection<ClassroomAssignmentAttemptResultDto>> AssignmentAttempts(Guid sessionId, Guid assignmentId, CancellationToken ct) => service.ListAssignmentAttemptsAsync(sessionId, assignmentId, Actor(), ct);
    [HttpGet("sessions/{sessionId:guid}/assignments/{assignmentId:guid}/grade-summary")] public Task<ClassroomAssignmentGradeSummaryDto> AssignmentGradeSummary(Guid sessionId, Guid assignmentId, CancellationToken ct) => service.GetAssignmentGradeSummaryAsync(sessionId, assignmentId, Actor(), ct);
    [HttpPut("sessions/{sessionId:guid}/assignments/{assignmentId:guid}/attempts/{attemptId:guid}/feedback")] public Task<ClassroomAssignmentAttemptResultDto> UpdateAssignmentAttemptFeedback(Guid sessionId, Guid assignmentId, Guid attemptId, UpdateClassroomAssignmentAttemptFeedbackRequest request, CancellationToken ct) => service.UpdateAssignmentAttemptFeedbackAsync(sessionId, assignmentId, attemptId, request, Actor(), ct);
}
