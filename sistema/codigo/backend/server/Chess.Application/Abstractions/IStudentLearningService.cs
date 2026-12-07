using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IStudentLearningService
{
    Task<IReadOnlyCollection<StudentEnrollmentDto>> ListMyLearningAsync(Guid studentUserId, CancellationToken ct);
    Task<IReadOnlyCollection<PublicAcademyMembershipDto>> ListMyAcademyMembershipsAsync(Guid userId, CancellationToken ct);
    Task<PublicAcademyMembershipStateDto> GetAcademyMembershipStateAsync(Guid academyId, Guid userId, CancellationToken ct);
    Task<PublicAcademyMembershipDto> JoinAcademyAsync(Guid academyId, Guid userId, CancellationToken ct);
    Task LeaveAcademyAsync(Guid academyId, Guid userId, CancellationToken ct);
    Task<ClassroomBoardDto> GetMyClassroomBoardAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct);
    Task<ClassroomBoardDto> MakeMyClassroomBoardMoveAsync(Guid classroomSessionId, MakeClassroomBoardMoveRequest request, Guid studentUserId, CancellationToken ct);
    Task<ClassroomBoardAnnotationsDto> GetMyClassroomBoardAnnotationsAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct);
    Task<ClassroomAttendanceDto> JoinClassroomAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct);
    Task<ClassroomAttendanceDto> LeaveClassroomAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct);
    Task<IReadOnlyCollection<ClassroomMessageDto>> ListClassroomMessagesAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct);
    Task<ClassroomMessageDto> SendClassroomMessageAsync(Guid classroomSessionId, SendClassroomMessageRequest request, Guid studentUserId, CancellationToken ct);
    Task<ClassroomAssignmentAttemptDto> SubmitAssignmentAttemptAsync(Guid classroomAssignmentId, SubmitClassroomAssignmentAttemptRequest request, Guid studentUserId, CancellationToken ct);
    Task<ClassroomExerciseResultsDto?> GetLatestExerciseResultsAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct);
    Task<IReadOnlyCollection<ClassroomActivityRankingDto>> GetLatestActivityRankingsAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct);
    Task<ClassroomAssignmentProgressDto> SaveAssignmentProgressMoveAsync(Guid classroomAssignmentId, SaveClassroomAssignmentProgressMoveRequest request, Guid studentUserId, CancellationToken ct);
    Task ResetAssignmentProgressAsync(Guid classroomAssignmentId, Guid studentUserId, CancellationToken ct);
    Task<CourseActivityAttemptDto> StartCourseActivityEvaluationAsync(Guid enrollmentId, Guid activityId, Guid studentUserId, CancellationToken ct);
    Task<CourseActivityAttemptDto> FinishCourseActivityEvaluationAsync(Guid enrollmentId, Guid activityId, Guid studentUserId, CancellationToken ct);
    Task CompleteCourseSheetAsync(Guid courseSheetId, Guid studentUserId, CancellationToken ct);
    Task<CourseSheetResultDto> SubmitCourseSheetResponseAsync(Guid courseSheetId, SubmitCourseSheetResponseRequest request, Guid studentUserId, CancellationToken ct);
    Task<StudentHomeworkSubmissionDto> SubmitHomeworkAsync(Guid courseSheetId, SubmitHomeworkRequest request, Guid studentUserId, CancellationToken ct);
    Task<HomeworkFileReferenceDto> GetMyHomeworkFileAsync(Guid submissionId, Guid studentUserId, CancellationToken ct);
    Task<HomeworkFileReferenceDto> GetCourseMaterialFileAsync(Guid courseSheetId, Guid studentUserId, CancellationToken ct);
    Task<EnrollmentDto> EnrollInPublicOfferingAsync(Guid offeringId, Guid studentUserId, CancellationToken ct);
    Task<PublicAcademyOfferingEnrollmentStateDto> GetPublicOfferingEnrollmentStateAsync(Guid offeringId, Guid studentUserId, CancellationToken ct);
    Task CancelMyEnrollmentAsync(Guid offeringId, Guid studentUserId, CancellationToken ct);
    Task<IReadOnlyCollection<StudentPaymentDto>> ListMyPaymentsAsync(Guid studentUserId, CancellationToken ct);
    Task<StudentPaymentDto> SubmitEnrollmentPaymentAsync(SubmitEnrollmentPaymentRequest request, Guid studentUserId, CancellationToken ct);
    Task<ProviderCheckoutDto> CreateProviderCheckoutAsync(Guid enrollmentId, Guid studentUserId, CancellationToken ct);
}
