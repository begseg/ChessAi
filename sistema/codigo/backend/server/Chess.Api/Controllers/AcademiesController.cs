using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Api.Infrastructure;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.Backoffice)]
[Route("api/v1/admin/academies")]
public sealed class AcademiesController(IAcademyAdministrationService service, IWebHostEnvironment environment, ILogger<AcademiesController> logger, ClassroomChatAttachmentStorage chatAttachments) : ControllerBase
{
    private const long MaximumImageBytes = 5 * 1024 * 1024;
    private static readonly Action<ILogger, Guid, Exception?> ObsoleteAcademyMediaCleanupFailed = LoggerMessage.Define<Guid>(
        LogLevel.Warning,
        new EventId(5102, "ObsoleteAcademyMediaCleanupFailed"),
        "Could not remove obsolete managed academy media for academy {AcademyId}; the current media reference remains durable.");
    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpGet("classroom-overview")]
    public Task<IReadOnlyCollection<AdminClassroomOverviewDto>> ClassroomOverview(CancellationToken ct) => service.ListClassroomOverviewAsync(Actor(), ct);

    [HttpGet("/api/v1/admin/reference/countries")]
    public Task<IReadOnlyCollection<CountryDto>> Countries(CancellationToken ct) => service.ListCountriesAsync(ct);
    [HttpGet] public Task<IReadOnlyCollection<AcademyDto>> List(CancellationToken ct) => service.ListAcademiesAsync(Actor(), ct);
    [HttpPost] public Task<AcademyDto> Create(CreateAcademyRequest request, CancellationToken ct) => service.CreateAcademyAsync(request, Actor(), ct);
    [HttpGet("{academyId:guid}")] public Task<AcademyDetailDto> Get(Guid academyId, CancellationToken ct) => service.GetAcademyAsync(academyId, Actor(), ct);
    [HttpPut("{academyId:guid}")] public Task<AcademyDetailDto> Update(Guid academyId, UpdateAcademyRequest request, CancellationToken ct) => service.UpdateAcademyAsync(academyId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/publication")] public Task<AcademyDetailDto> UpdatePublication(Guid academyId, UpdateAcademyPublicationRequest request, CancellationToken ct) => service.UpdateAcademyPublicationAsync(academyId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/tournaments")] public Task<IReadOnlyCollection<AcademyTournamentDto>> Tournaments(Guid academyId, CancellationToken ct) => service.ListAcademyTournamentsAsync(academyId, Actor(), ct);
    [HttpGet("{academyId:guid}/tournaments/configuration")] public Task<AcademyTournamentConfigurationDto> TournamentConfiguration(Guid academyId, CancellationToken ct) => service.GetAcademyTournamentConfigurationAsync(academyId, Actor(), ct);
    [HttpPost("{academyId:guid}/tournaments")] public Task<AcademyTournamentDto> CreateTournament(Guid academyId, CreateAcademyTournamentRequest request, CancellationToken ct) => service.CreateAcademyTournamentAsync(academyId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/tournaments/{tournamentId:guid}")] public Task<AcademyTournamentDetailDto> Tournament(Guid academyId, Guid tournamentId, CancellationToken ct) => service.GetAcademyTournamentAsync(academyId, tournamentId, Actor(), ct);

    [HttpPost("{academyId:guid}/media")]
    [RequestSizeLimit(MaximumImageBytes * 2)]
    [EnableRateLimiting("media-image-upload")]
    public async Task<AcademyDetailDto> UploadMedia(Guid academyId, [FromForm] AcademyMediaUploadRequest request, CancellationToken ct)
    {
        var existing = await service.GetAcademyAsync(academyId, Actor(), ct);
        // Validate the complete request before creating its academy directory or replacing either file.
        var logoUpload = await AcademyImageUploadPolicy.ReadAsync(request.Logo, MaximumImageBytes, ct);
        var bannerUpload = await AcademyImageUploadPolicy.ReadAsync(request.Banner, MaximumImageBytes, ct);
        string? logo = null;
        string? banner = null;
        try
        {
            logo = await SaveImageAsync(academyId, "logo", logoUpload, ct);
            banner = await SaveImageAsync(academyId, "banner", bannerUpload, ct);
            if (logo is null && banner is null) return existing;
            await service.UpdateMediaAsync(academyId, Actor(), logo ?? existing.LogoPath, banner ?? existing.BannerPath, ct);
        }
        catch
        {
            DeleteManagedImage(academyId, logo);
            DeleteManagedImage(academyId, banner);
            throw;
        }
        DeleteManagedImage(academyId, existing.LogoPath, logo);
        DeleteManagedImage(academyId, existing.BannerPath, banner);
        return await service.GetAcademyAsync(academyId, Actor(), ct);
    }

    [HttpDelete("{academyId:guid}/media/{kind}")]
    public async Task<AcademyDetailDto> DeleteMedia(Guid academyId, string kind, CancellationToken ct)
    {
        var existing = await service.GetAcademyAsync(academyId, Actor(), ct);
        var isLogo = string.Equals(kind, "logo", StringComparison.OrdinalIgnoreCase);
        var isBanner = string.Equals(kind, "banner", StringComparison.OrdinalIgnoreCase);
        if (!isLogo && !isBanner) throw new BadHttpRequestException("Only logo or banner managed media can be removed.");

        var obsoletePath = isLogo ? existing.LogoPath : existing.BannerPath;
        if (string.IsNullOrWhiteSpace(obsoletePath)) return existing;
        await service.RemoveMediaAsync(academyId, Actor(), isLogo, ct);
        DeleteManagedImage(academyId, obsoletePath);
        return await service.GetAcademyAsync(academyId, Actor(), ct);
    }

    [HttpGet("{academyId:guid}/courses")] public Task<IReadOnlyCollection<CourseDto>> Courses(Guid academyId, CancellationToken ct) => service.ListCoursesAsync(academyId, Actor(), ct);
    [HttpPost("{academyId:guid}/courses")] public Task<CourseDto> CreateCourse(Guid academyId, CreateCourseRequest request, CancellationToken ct) => service.CreateCourseAsync(academyId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}")] public Task<CourseDto> UpdateCourse(Guid academyId, Guid courseId, UpdateCourseRequest request, CancellationToken ct) => service.UpdateCourseAsync(academyId, courseId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/publication")] public Task<CourseDto> UpdateCoursePublication(Guid academyId, Guid courseId, UpdateCoursePublicationRequest request, CancellationToken ct) => service.UpdateCoursePublicationAsync(academyId, courseId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/courses/{courseId:guid}/modules")] public Task<IReadOnlyCollection<CourseModuleDto>> Modules(Guid academyId, Guid courseId, CancellationToken ct) => service.ListCourseModulesAsync(academyId, courseId, Actor(), ct);
    [HttpGet("{academyId:guid}/courses/{courseId:guid}/content")] public Task<IReadOnlyCollection<CourseContentModuleDto>> Content(Guid academyId, Guid courseId, CancellationToken ct) => service.GetCourseContentAsync(academyId, courseId, Actor(), ct);
    [HttpPost("{academyId:guid}/courses/{courseId:guid}/modules")] public Task<CourseModuleDto> CreateModule(Guid academyId, Guid courseId, CreateCourseModuleRequest request, CancellationToken ct) => service.CreateCourseModuleAsync(academyId, courseId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/order")] public Task<IReadOnlyCollection<CourseModuleDto>> ReorderModules(Guid academyId, Guid courseId, ReorderCourseModulesRequest request, CancellationToken ct) => service.ReorderCourseModulesAsync(academyId, courseId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}")] public Task<CourseModuleDto> UpdateModule(Guid academyId, Guid courseId, Guid moduleId, UpdateCourseModuleRequest request, CancellationToken ct) => service.UpdateCourseModuleAsync(academyId, courseId, moduleId, request, Actor(), ct);
    [HttpDelete("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}")]
    public async Task<IActionResult> DeleteModule(Guid academyId, Guid courseId, Guid moduleId, CancellationToken ct)
    {
        await service.DeleteCourseModuleAsync(academyId, courseId, moduleId, Actor(), ct);
        return NoContent();
    }
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}")] public Task<CourseCategoryDto> UpdateCategory(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, UpdateCourseCategoryRequest request, CancellationToken ct) => service.UpdateCourseCategoryAsync(academyId, courseId, moduleId, categoryId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/order")] public Task<IReadOnlyCollection<CourseCategoryDto>> ReorderCategories(Guid academyId, Guid courseId, Guid moduleId, ReorderCourseCategoriesRequest request, CancellationToken ct) => service.ReorderCourseCategoriesAsync(academyId, courseId, moduleId, request, Actor(), ct);
    [HttpDelete("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, CancellationToken ct)
    {
        await service.DeleteCourseCategoryAsync(academyId, courseId, moduleId, categoryId, Actor(), ct);
        return NoContent();
    }
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}")] public Task<CourseActivityDto> UpdateActivity(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, UpdateCourseActivityRequest request, CancellationToken ct) => service.UpdateCourseActivityAsync(academyId, courseId, moduleId, categoryId, activityId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/visibility")] public Task<CourseActivityDto> SetActivityVisibility(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, UpdateCourseActivityVisibilityRequest request, CancellationToken ct) => service.SetCourseActivityVisibilityAsync(academyId, courseId, moduleId, categoryId, activityId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/order")] public Task<IReadOnlyCollection<CourseActivityDto>> ReorderActivities(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, ReorderCourseActivitiesRequest request, CancellationToken ct) => service.ReorderCourseActivitiesAsync(academyId, courseId, moduleId, categoryId, request, Actor(), ct);
    [HttpDelete("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}")]
    public async Task<IActionResult> DeleteActivity(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, CancellationToken ct)
    {
        await service.DeleteCourseActivityAsync(academyId, courseId, moduleId, categoryId, activityId, Actor(), ct);
        return NoContent();
    }
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/{sheetId:guid}")] public Task<CourseSheetDto> UpdateSheet(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, UpdateCourseSheetRequest request, CancellationToken ct) => service.UpdateCourseSheetAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/order")] public Task<IReadOnlyCollection<CourseSheetDto>> ReorderSheets(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, ReorderCourseSheetsRequest request, CancellationToken ct) => service.ReorderCourseSheetsAsync(academyId, courseId, moduleId, categoryId, activityId, request, Actor(), ct);
    [HttpDelete("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/{sheetId:guid}")]
    public async Task<IActionResult> DeleteSheet(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, CancellationToken ct) { await service.DeleteCourseSheetAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, Actor(), ct); return NoContent(); }
    [HttpPost("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/{sheetId:guid}/options")] public Task<CourseSheetOptionDto> CreateSheetOption(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, CreateCourseSheetOptionRequest request, CancellationToken ct) => service.CreateCourseSheetOptionAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/{sheetId:guid}/options/order")] public Task<IReadOnlyCollection<CourseSheetOptionDto>> ReorderSheetOptions(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, ReorderCourseSheetOptionsRequest request, CancellationToken ct) => service.ReorderCourseSheetOptionsAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/{sheetId:guid}/options/{optionId:guid}")] public Task<CourseSheetOptionDto> UpdateSheetOption(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, Guid optionId, UpdateCourseSheetOptionRequest request, CancellationToken ct) => service.UpdateCourseSheetOptionAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, optionId, request, Actor(), ct);
    [HttpDelete("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/{sheetId:guid}/options/{optionId:guid}")]
    public async Task<IActionResult> DeleteSheetOption(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, Guid optionId, CancellationToken ct) { await service.DeleteCourseSheetOptionAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, optionId, Actor(), ct); return NoContent(); }
    [HttpGet("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets/{sheetId:guid}/results")] public Task<IReadOnlyCollection<CourseSheetResultDto>> SheetResults(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, CancellationToken ct) => service.ListCourseSheetResultsAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, Actor(), ct);
    [HttpPost("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories")] public Task<CourseCategoryDto> CreateCategory(Guid academyId, Guid courseId, Guid moduleId, CreateCourseCategoryRequest request, CancellationToken ct) => service.CreateCourseCategoryAsync(academyId, courseId, moduleId, request, Actor(), ct);
    [HttpPost("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities")] public Task<CourseActivityDto> CreateActivity(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, CreateCourseActivityRequest request, CancellationToken ct) => service.CreateCourseActivityAsync(academyId, courseId, moduleId, categoryId, request, Actor(), ct);
    [HttpPost("{academyId:guid}/courses/{courseId:guid}/modules/{moduleId:guid}/categories/{categoryId:guid}/activities/{activityId:guid}/sheets")] public Task<CourseSheetDto> CreateSheet(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, CreateCourseSheetRequest request, CancellationToken ct) => service.CreateCourseSheetAsync(academyId, courseId, moduleId, categoryId, activityId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/courses/{courseId:guid}/offerings")] public Task<IReadOnlyCollection<CourseOfferingDto>> Offerings(Guid academyId, Guid courseId, CancellationToken ct) => service.ListOfferingsAsync(academyId, courseId, Actor(), ct);
    [HttpGet("{academyId:guid}/teachers")] public Task<IReadOnlyCollection<AcademyTeacherDto>> Teachers(Guid academyId, CancellationToken ct) => service.ListAcademyTeachersAsync(academyId, Actor(), ct);
    [HttpGet("{academyId:guid}/teacher-candidates")] public Task<IReadOnlyCollection<AcademyTeacherCandidateDto>> TeacherCandidates(Guid academyId, [FromQuery] string? search, CancellationToken ct) => service.SearchAcademyTeacherCandidatesAsync(academyId, search, Actor(), ct);
    [HttpPost("{academyId:guid}/teachers")] public Task<AcademyTeacherDto> AddTeacher(Guid academyId, AddAcademyTeacherRequest request, CancellationToken ct) => service.AddAcademyTeacherAsync(academyId, request, Actor(), ct);
    [HttpDelete("{academyId:guid}/teachers/{teacherUserId:guid}")]
    public async Task<IActionResult> RemoveTeacher(Guid academyId, Guid teacherUserId, CancellationToken ct) { await service.RemoveAcademyTeacherAsync(academyId, teacherUserId, Actor(), ct); return NoContent(); }
    [HttpGet("{academyId:guid}/offering-teachers")] public Task<IReadOnlyCollection<AcademyOfferingTeacherDto>> OfferingTeachers(Guid academyId, CancellationToken ct) => service.ListOfferingTeachersAsync(academyId, Actor(), ct);
    [HttpPost("{academyId:guid}/courses/{courseId:guid}/offerings")] public Task<CourseOfferingDto> CreateOffering(Guid academyId, Guid courseId, CreateCourseOfferingRequest request, CancellationToken ct) => service.CreateOfferingAsync(academyId, courseId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}")] public Task<CourseOfferingDto> UpdateOffering(Guid academyId, Guid offeringId, UpdateCourseOfferingRequest request, CancellationToken ct) => service.UpdateOfferingAsync(academyId, offeringId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/teacher")] public Task<CourseOfferingDto> AssignOfferingTeacher(Guid academyId, Guid offeringId, AssignCourseOfferingTeacherRequest request, CancellationToken ct) => service.AssignOfferingTeacherAsync(academyId, offeringId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/publication")] public Task<CourseOfferingDto> UpdateOfferingPublication(Guid academyId, Guid offeringId, UpdateCourseOfferingPublicationRequest request, CancellationToken ct) => service.UpdateOfferingPublicationAsync(academyId, offeringId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/status")] public Task<CourseOfferingDto> UpdateOfferingStatus(Guid academyId, Guid offeringId, UpdateCourseOfferingStatusRequest request, CancellationToken ct) => service.UpdateOfferingStatusAsync(academyId, offeringId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/classroom-configuration")] public Task<CourseOfferingDto> UpdateOfferingClassroomConfiguration(Guid academyId, Guid offeringId, UpdateOfferingClassroomConfigurationRequest request, CancellationToken ct) => service.UpdateOfferingClassroomConfigurationAsync(academyId, offeringId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/enrollments")] public Task<IReadOnlyCollection<EnrollmentDto>> Enrollments(Guid academyId, Guid offeringId, CancellationToken ct) => service.ListEnrollmentsAsync(academyId, offeringId, Actor(), ct);
    [HttpGet("{academyId:guid}/students")] public Task<IReadOnlyCollection<AcademyStudentEnrollmentDto>> Students(Guid academyId, CancellationToken ct) => service.ListAcademyStudentEnrollmentsAsync(academyId, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/enrollments")] public Task<EnrollmentDto> CreateEnrollment(Guid academyId, Guid offeringId, CreateEnrollmentRequest request, CancellationToken ct) => service.CreateEnrollmentAsync(academyId, offeringId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/enrollments/{enrollmentId:guid}/status")] public Task<EnrollmentDto> UpdateEnrollmentStatus(Guid academyId, Guid offeringId, Guid enrollmentId, UpdateEnrollmentStatusRequest request, CancellationToken ct) => service.UpdateEnrollmentStatusAsync(academyId, offeringId, enrollmentId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions")] public Task<IReadOnlyCollection<ClassroomSessionDto>> ClassroomSessions(Guid academyId, Guid offeringId, CancellationToken ct) => service.ListClassroomSessionsAsync(academyId, offeringId, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions")] public Task<ClassroomSessionDto> CreateClassroomSession(Guid academyId, Guid offeringId, CreateClassroomSessionRequest request, CancellationToken ct) => service.CreateClassroomSessionAsync(academyId, offeringId, request, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/recurring")] public Task<IReadOnlyCollection<ClassroomSessionDto>> CreateRecurringClassroomSessions(Guid academyId, Guid offeringId, CreateRecurringClassroomSessionsRequest request, CancellationToken ct) => service.CreateRecurringClassroomSessionsAsync(academyId, offeringId, request, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/close")] public Task<ClassroomSessionDto> CloseClassroomSession(Guid academyId, Guid offeringId, Guid sessionId, CancellationToken ct) => service.CloseClassroomSessionAsync(academyId, offeringId, sessionId, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/cancel")] public Task<ClassroomSessionDto> CancelClassroomSession(Guid academyId, Guid offeringId, Guid sessionId, CancellationToken ct) => service.CancelClassroomSessionAsync(academyId, offeringId, sessionId, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/attendance")] public Task<IReadOnlyCollection<ClassroomAttendanceDto>> Attendance(Guid academyId, Guid offeringId, Guid sessionId, CancellationToken ct) => service.ListClassroomAttendanceAsync(academyId, offeringId, sessionId, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/attendance/{studentUserId:guid}")] public Task<ClassroomAttendanceDto> RegisterAttendance(Guid academyId, Guid offeringId, Guid sessionId, Guid studentUserId, CancellationToken ct) => service.RegisterClassroomAttendanceAsync(academyId, offeringId, sessionId, studentUserId, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/messages")] public Task<IReadOnlyCollection<ClassroomMessageDto>> Messages(Guid academyId, Guid offeringId, Guid sessionId, CancellationToken ct) => service.ListClassroomMessagesAsync(academyId, offeringId, sessionId, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/messages")]
    public Task<ClassroomMessageDto> SendMessage(Guid academyId, Guid offeringId, Guid sessionId, SendClassroomMessageRequest request, CancellationToken ct)
    {
        if (HasAttachmentReference(request) && !chatAttachments.MatchesForSender(sessionId, Actor(), request.AttachmentKey, request.AttachmentFileName, request.AttachmentContentType)) throw new BadHttpRequestException("Managed chat attachment was not found.");
        return service.SendClassroomMessageAsync(academyId, offeringId, sessionId, request, Actor(), ct);
    }
    private static bool HasAttachmentReference(SendClassroomMessageRequest request) => !string.IsNullOrWhiteSpace(request.AttachmentKey) || !string.IsNullOrWhiteSpace(request.AttachmentFileName) || !string.IsNullOrWhiteSpace(request.AttachmentContentType);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/assignments")] public Task<IReadOnlyCollection<ClassroomAssignmentDto>> Assignments(Guid academyId, Guid offeringId, Guid sessionId, CancellationToken ct) => service.ListClassroomAssignmentsAsync(academyId, offeringId, sessionId, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/assignments/{assignmentId:guid}/attempts")] public Task<IReadOnlyCollection<ClassroomAssignmentAttemptResultDto>> AssignmentAttempts(Guid academyId, Guid offeringId, Guid sessionId, Guid assignmentId, CancellationToken ct) => service.ListClassroomAssignmentAttemptsAsync(academyId, offeringId, sessionId, assignmentId, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/assignments/{assignmentId:guid}/grade-summary")] public Task<ClassroomAssignmentGradeSummaryDto> AssignmentGradeSummary(Guid academyId, Guid offeringId, Guid sessionId, Guid assignmentId, CancellationToken ct) => service.GetClassroomAssignmentGradeSummaryAsync(academyId, offeringId, sessionId, assignmentId, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/assignments/{assignmentId:guid}/attempts/{attemptId:guid}/feedback")] public Task<ClassroomAssignmentAttemptResultDto> UpdateAssignmentFeedback(Guid academyId, Guid offeringId, Guid sessionId, Guid assignmentId, Guid attemptId, UpdateClassroomAssignmentAttemptFeedbackRequest request, CancellationToken ct) => service.UpdateClassroomAssignmentAttemptFeedbackAsync(academyId, offeringId, sessionId, assignmentId, attemptId, request, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/assignments")] public Task<ClassroomAssignmentDto> CreateAssignment(Guid academyId, Guid offeringId, Guid sessionId, CreateClassroomAssignmentRequest request, CancellationToken ct) => service.CreateClassroomAssignmentAsync(academyId, offeringId, sessionId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board")] public Task<ClassroomBoardDto> Board(Guid academyId, Guid offeringId, Guid sessionId, CancellationToken ct) => service.GetClassroomBoardAsync(academyId, offeringId, sessionId, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/moves")] public Task<ClassroomBoardDto> MoveBoard(Guid academyId, Guid offeringId, Guid sessionId, MakeClassroomBoardMoveRequest request, CancellationToken ct) => service.MakeClassroomBoardMoveAsync(academyId, offeringId, sessionId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/fen")] public Task<ClassroomBoardDto> LoadBoardFen(Guid academyId, Guid offeringId, Guid sessionId, LoadClassroomBoardFenRequest request, CancellationToken ct) => service.LoadClassroomBoardFenAsync(academyId, offeringId, sessionId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/pgn")] public Task<ClassroomBoardDto> LoadBoardPgn(Guid academyId, Guid offeringId, Guid sessionId, LoadClassroomBoardPgnRequest request, CancellationToken ct) => service.LoadClassroomBoardPgnAsync(academyId, offeringId, sessionId, request, Actor(), ct);
    [HttpPut("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/pgn/selection")] public Task<ClassroomBoardDto> SelectBoardPgnNode(Guid academyId, Guid offeringId, Guid sessionId, SelectClassroomBoardPgnNodeRequest request, CancellationToken ct) => service.SelectClassroomBoardPgnNodeAsync(academyId, offeringId, sessionId, request, Actor(), ct);
    [HttpGet("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/annotations")] public Task<ClassroomBoardAnnotationsDto> BoardAnnotations(Guid academyId, Guid offeringId, Guid sessionId, CancellationToken ct) => service.GetClassroomBoardAnnotationsAsync(academyId, offeringId, sessionId, Actor(), ct);
    [HttpPost("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/annotations")] public Task<ClassroomBoardAnnotationsDto> CreateBoardAnnotation(Guid academyId, Guid offeringId, Guid sessionId, CreateClassroomBoardAnnotationRequest request, CancellationToken ct) => service.CreateClassroomBoardAnnotationAsync(academyId, offeringId, sessionId, request, Actor(), ct);
    [HttpDelete("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/annotations/{annotationId:guid}")] public Task<ClassroomBoardAnnotationsDto> DeleteBoardAnnotation(Guid academyId, Guid offeringId, Guid sessionId, Guid annotationId, [FromQuery] long expectedRevision, CancellationToken ct) => service.DeleteClassroomBoardAnnotationAsync(academyId, offeringId, sessionId, annotationId, expectedRevision, Actor(), ct);
    [HttpDelete("{academyId:guid}/offerings/{offeringId:guid}/classroom-sessions/{sessionId:guid}/board/annotations")] public Task<ClassroomBoardAnnotationsDto> ClearBoardAnnotations(Guid academyId, Guid offeringId, Guid sessionId, [FromQuery] long expectedRevision, CancellationToken ct) => service.ClearClassroomBoardAnnotationsAsync(academyId, offeringId, sessionId, expectedRevision, Actor(), ct);

    private async Task<string?> SaveImageAsync(Guid academyId, string kind, ValidatedImageUpload? upload, CancellationToken ct)
    {
        if (upload is null) return null;
        var directory = Path.Combine(AcademyMediaRoot(), academyId.ToString("N"));
        Directory.CreateDirectory(directory);
        var fileName = $"{kind}-{Guid.NewGuid():N}{upload.Extension}";
        var path = Path.Combine(directory, fileName);
        var temporaryPath = path + ".uploading";
        await System.IO.File.WriteAllBytesAsync(temporaryPath, upload.Content, ct);
        System.IO.File.Move(temporaryPath, path, true);
        return $"/uploads/academies/{academyId:N}/{fileName}";
    }

    private void DeleteManagedImage(Guid academyId, string? publicPath, string? replacementPath = null)
    {
        if (string.IsNullOrWhiteSpace(publicPath) || string.Equals(publicPath, replacementPath, StringComparison.Ordinal)) return;
        var prefix = $"/uploads/academies/{academyId:N}/";
        if (!publicPath.StartsWith(prefix, StringComparison.Ordinal)) return;
        var fileName = publicPath[prefix.Length..];
        if (fileName.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar, '/', '\\']) >= 0) return;
        var candidate = Path.Combine(AcademyMediaRoot(), academyId.ToString("N"), fileName);
        try
        {
            if (System.IO.File.Exists(candidate)) System.IO.File.Delete(candidate);
        }
        catch (IOException exception)
        {
            ObsoleteAcademyMediaCleanupFailed(logger, academyId, exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            ObsoleteAcademyMediaCleanupFailed(logger, academyId, exception);
        }
    }

    private string AcademyMediaRoot() => Path.Combine(environment.ContentRootPath, "App_Data", "academy-media");
}

public sealed class AcademyMediaUploadRequest { public IFormFile? Logo { get; init; } public IFormFile? Banner { get; init; } }
