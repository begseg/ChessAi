using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Api.Infrastructure;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/learning")]
public sealed class LearningController(IStudentLearningService service, ChessDbContext db, PaymentProofStorage proofs, ClassroomChatAttachmentStorage chatAttachments, CourseHomeworkFileStorage homeworkFiles) : ControllerBase
{
    [HttpGet("mine")]
    public Task<IReadOnlyCollection<StudentEnrollmentDto>> Mine(CancellationToken ct) => service.ListMyLearningAsync(Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpGet("academy-memberships")]
    public Task<IReadOnlyCollection<PublicAcademyMembershipDto>> AcademyMemberships(CancellationToken ct) => service.ListMyAcademyMembershipsAsync(Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpGet("academies/{academyId:guid}/membership-state")]
    public Task<PublicAcademyMembershipStateDto> AcademyMembershipState(Guid academyId, CancellationToken ct) => service.GetAcademyMembershipStateAsync(academyId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("academies/{academyId:guid}/join")]
    public Task<PublicAcademyMembershipDto> JoinAcademy(Guid academyId, CancellationToken ct) => service.JoinAcademyAsync(academyId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("academies/{academyId:guid}/leave")]
    public async Task<IActionResult> LeaveAcademy(Guid academyId, CancellationToken ct) { await service.LeaveAcademyAsync(academyId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct); return NoContent(); }

    [HttpGet("classroom-sessions/{classroomSessionId:guid}/board")]
    public Task<ClassroomBoardDto> Board(Guid classroomSessionId, CancellationToken ct) => service.GetMyClassroomBoardAsync(classroomSessionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("classroom-sessions/{classroomSessionId:guid}/board/moves")]
    public Task<ClassroomBoardDto> MoveBoard(Guid classroomSessionId, MakeClassroomBoardMoveRequest request, CancellationToken ct) => service.MakeMyClassroomBoardMoveAsync(classroomSessionId, request, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpGet("classroom-sessions/{classroomSessionId:guid}/board/annotations")]
    public Task<ClassroomBoardAnnotationsDto> BoardAnnotations(Guid classroomSessionId, CancellationToken ct) => service.GetMyClassroomBoardAnnotationsAsync(classroomSessionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("classroom-sessions/{classroomSessionId:guid}/attendance/join")]
    public Task<ClassroomAttendanceDto> Join(Guid classroomSessionId, CancellationToken ct) => service.JoinClassroomAsync(classroomSessionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("classroom-sessions/{classroomSessionId:guid}/attendance/leave")]
    public Task<ClassroomAttendanceDto> Leave(Guid classroomSessionId, CancellationToken ct) => service.LeaveClassroomAsync(classroomSessionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpGet("classroom-sessions/{classroomSessionId:guid}/messages")]
    public Task<IReadOnlyCollection<ClassroomMessageDto>> Messages(Guid classroomSessionId, CancellationToken ct) => service.ListClassroomMessagesAsync(classroomSessionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("classroom-sessions/{classroomSessionId:guid}/messages")]
    public Task<ClassroomMessageDto> SendMessage(Guid classroomSessionId, SendClassroomMessageRequest request, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        if (HasAttachmentReference(request) && !chatAttachments.MatchesForSender(classroomSessionId, actor, request.AttachmentKey, request.AttachmentFileName, request.AttachmentContentType)) throw new BadHttpRequestException("Managed chat attachment was not found.");
        return service.SendClassroomMessageAsync(classroomSessionId, request, actor, ct);
    }

    private static bool HasAttachmentReference(SendClassroomMessageRequest request) => !string.IsNullOrWhiteSpace(request.AttachmentKey) || !string.IsNullOrWhiteSpace(request.AttachmentFileName) || !string.IsNullOrWhiteSpace(request.AttachmentContentType);

    [HttpPost("assignments/{classroomAssignmentId:guid}/attempts")]
    public Task<ClassroomAssignmentAttemptDto> SubmitAttempt(Guid classroomAssignmentId, SubmitClassroomAssignmentAttemptRequest request, CancellationToken ct) => service.SubmitAssignmentAttemptAsync(classroomAssignmentId, request, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpGet("classroom-sessions/{classroomSessionId:guid}/exercise-results/latest")]
    public Task<ClassroomExerciseResultsDto?> LatestExerciseResults(Guid classroomSessionId, CancellationToken ct) => service.GetLatestExerciseResultsAsync(classroomSessionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpGet("classroom-sessions/{classroomSessionId:guid}/activity-rankings/latest")]
    public Task<IReadOnlyCollection<ClassroomActivityRankingDto>> LatestActivityRankings(Guid classroomSessionId, CancellationToken ct) => service.GetLatestActivityRankingsAsync(classroomSessionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("assignments/{classroomAssignmentId:guid}/progress/moves")]
    public Task<ClassroomAssignmentProgressDto> SaveProgressMove(Guid classroomAssignmentId, SaveClassroomAssignmentProgressMoveRequest request, CancellationToken ct) => service.SaveAssignmentProgressMoveAsync(classroomAssignmentId, request, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("assignments/{classroomAssignmentId:guid}/progress/reset")]
    public async Task<IActionResult> ResetProgress(Guid classroomAssignmentId, CancellationToken ct) { await service.ResetAssignmentProgressAsync(classroomAssignmentId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct); return NoContent(); }

    [HttpPost("enrollments/{enrollmentId:guid}/activities/{activityId:guid}/evaluation/start")]
    public Task<CourseActivityAttemptDto> StartEvaluation(Guid enrollmentId, Guid activityId, CancellationToken ct) => service.StartCourseActivityEvaluationAsync(enrollmentId, activityId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("enrollments/{enrollmentId:guid}/activities/{activityId:guid}/evaluation/finish")]
    public Task<CourseActivityAttemptDto> FinishEvaluation(Guid enrollmentId, Guid activityId, CancellationToken ct) => service.FinishCourseActivityEvaluationAsync(enrollmentId, activityId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("course-sheets/{courseSheetId:guid}/complete")]
    public async Task<IActionResult> CompleteCourseSheet(Guid courseSheetId, CancellationToken ct)
    {
        await service.CompleteCourseSheetAsync(courseSheetId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);
        return NoContent();
    }

    [HttpPost("course-sheets/{courseSheetId:guid}/responses")]
    public Task<CourseSheetResultDto> SubmitCourseSheetResponse(Guid courseSheetId, SubmitCourseSheetResponseRequest request, CancellationToken ct) => service.SubmitCourseSheetResponseAsync(courseSheetId, request, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("enrollments/{enrollmentId:guid}/homework/{courseSheetId:guid}/submission"), EnableRateLimiting("media-image-upload")]
    public async Task<StudentHomeworkSubmissionDto> SubmitHomework(Guid enrollmentId, Guid courseSheetId, [FromForm] HomeworkUploadRequest request, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var file = await homeworkFiles.SaveSubmissionAsync(enrollmentId, courseSheetId, request.File, ct);
        try { return await service.SubmitHomeworkAsync(courseSheetId, new SubmitHomeworkRequest(enrollmentId, file.Key, file.FileName, file.ContentType, file.Size), actor, ct); }
        catch { homeworkFiles.Delete(file.Key); throw; }
    }

    [HttpGet("homework-submissions/{submissionId:guid}/file")]
    public async Task<IActionResult> DownloadHomework(Guid submissionId, CancellationToken ct)
    {
        var reference = await service.GetMyHomeworkFileAsync(submissionId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);
        var file = homeworkFiles.Open(reference.FileKey, reference.FileName, reference.ContentType);
        return File(file.Stream, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    [HttpGet("course-sheets/{courseSheetId:guid}/material")]
    public async Task<IActionResult> DownloadCourseMaterial(Guid courseSheetId, CancellationToken ct)
    {
        var reference = await service.GetCourseMaterialFileAsync(courseSheetId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);
        var file = homeworkFiles.Open(reference.FileKey, reference.FileName, reference.ContentType);
        return File(file.Stream, file.ContentType, file.FileName, enableRangeProcessing: true);
    }

    [HttpPost("academy-offerings/{offeringId:guid}/enroll")]
    public Task<EnrollmentDto> EnrollInPublicOffering(Guid offeringId, CancellationToken ct) => service.EnrollInPublicOfferingAsync(offeringId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpGet("academy-offerings/{offeringId:guid}/enrollment-state")]
    public Task<PublicAcademyOfferingEnrollmentStateDto> PublicOfferingEnrollmentState(Guid offeringId, CancellationToken ct) => service.GetPublicOfferingEnrollmentStateAsync(offeringId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("academy-offerings/{offeringId:guid}/cancel-enrollment")]
    public async Task<IActionResult> CancelEnrollment(Guid offeringId, CancellationToken ct) { await service.CancelMyEnrollmentAsync(offeringId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct); return NoContent(); }

    [HttpGet("payments")]
    public Task<IReadOnlyCollection<StudentPaymentDto>> Payments(CancellationToken ct) => service.ListMyPaymentsAsync(Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("payments")]
    public Task<StudentPaymentDto> SubmitPayment(SubmitEnrollmentPaymentRequest request, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        if (!string.IsNullOrWhiteSpace(request.ManagedProofKey) && !proofs.Exists(actor, request.EnrollmentId, request.ManagedProofKey))
            throw new BadHttpRequestException("Managed payment proof was not found.");
        return service.SubmitEnrollmentPaymentAsync(request, actor, ct);
    }

    [HttpPost("payments/{enrollmentId:guid}/mercadopago/checkout")]
    public Task<ProviderCheckoutDto> CreateMercadoPagoCheckout(Guid enrollmentId, CancellationToken ct) =>
        service.CreateProviderCheckoutAsync(enrollmentId, Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!), ct);

    [HttpPost("payments/{enrollmentId:guid}/proof")]
    [EnableRateLimiting("media-image-upload")]
    public async Task<ManagedPaymentProofDto> UploadPaymentProof(Guid enrollmentId, [FromForm] PaymentProofUploadRequest request, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var payable = await db.Enrollments.AsNoTracking().AnyAsync(item => item.Id == enrollmentId && item.StudentUserId == actor && item.Status == EnrollmentStatus.Pending && item.Amount > 0, ct);
        if (!payable) throw new DomainException("payment.enrollment_not_payable", "Only a pending paid enrollment can attach a proof.");
        var proof = await proofs.SaveAsync(actor, enrollmentId, request.File, ct);
        return new ManagedPaymentProofDto(proof.Key, proof.FileName);
    }

    [HttpGet("payments/{paymentId:guid}/proof")]
    public async Task<IActionResult> DownloadPaymentProof(Guid paymentId, CancellationToken ct)
    {
        var actor = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var key = await db.EnrollmentPayments.AsNoTracking().Where(item => item.Id == paymentId && item.StudentUserId == actor).Select(item => item.ManagedProofKey).SingleOrDefaultAsync(ct);
        if (string.IsNullOrEmpty(key)) throw new DomainException("payment.proof_not_found", "Payment proof was not found.");
        var proof = proofs.Open(key);
        return File(proof.Stream, proof.ContentType, proof.FileName, enableRangeProcessing: true);
    }
}

public sealed class PaymentProofUploadRequest { public IFormFile? File { get; init; } }
public sealed class HomeworkUploadRequest { public IFormFile? File { get; init; } }
