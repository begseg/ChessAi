using Chess.Application.Abstractions;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Infrastructure.Integrations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;
using System.Text.Json;

namespace Chess.Infrastructure.Persistence;

internal sealed class TeachingService(ChessDbContext db, IChessRulesEngine rulesEngine, IClock clock, IClassroomRealtimePublisher realtime, IOptions<JitsiOptions> jitsi, ClassroomMessageModerationPolicy messageModeration, ITeachingScopeAccessService teachingAccess) : ITeachingService
{
    public async Task<IReadOnlyCollection<TeacherClassroomSessionDto>> ListMineAsync(Guid teacherUserId, CancellationToken ct) => (await Query(teacherUserId).ToListAsync(ct)).Select(Map).ToArray();
    public async Task<IReadOnlyCollection<TeacherCourseGroupDto>> ListGroupsAsync(Guid teacherUserId, CancellationToken ct)
    {
        var groups = await (from offering in db.CourseOfferings.AsNoTracking()
                            join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
                            join academy in db.Academies.AsNoTracking() on offering.AcademyId equals academy.Id
                            where offering.TeacherUserId == teacherUserId
                            orderby offering.EndsAtUtc descending, offering.Name
                            select new TeacherCourseGroupRow(offering.Id, academy.Id, academy.Name, course.Id, course.Code, course.Name, offering.Name, offering.Description, offering.StartsAtUtc, offering.EndsAtUtc, offering.Schedule, offering.Status, offering.SessionCount, offering.ClassroomMode, offering.ClassroomAvailableFromUtc)).ToListAsync(ct);
        if (groups.Count == 0) return [];

        var sessions = await Query(teacherUserId).ToListAsync(ct);
        return groups.Select(group => new TeacherCourseGroupDto(
            group.OfferingId,
            group.AcademyId,
            group.AcademyName,
            group.CourseId,
            group.CourseCode,
            group.CourseName,
            group.OfferingName,
            group.OfferingDescription,
            group.StartsAtUtc,
            group.EndsAtUtc,
            group.Schedule,
            group.Status.ToString(),
            group.SessionCount,
            sessions.Where(item => item.Session.OfferingId == group.OfferingId).Select(Map).ToArray(),
            group.ClassroomMode.ToString(),
            group.ClassroomAvailableFromUtc)).ToArray();
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> GetSessionCourseContentAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var courseId = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.CourseId).SingleAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<TeacherEvaluationResultsDto> GetEvaluationResultsAsync(Guid sessionId, Guid activityId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var offering = await db.CourseOfferings.AsNoTracking().SingleAsync(x => x.Id == session.OfferingId, ct);
        var activity = await ActivityForCourseAsync(activityId, offering.CourseId, ct);
        if (activity.ActivityType != CourseActivityTypes.Test)
            throw new DomainException("course_activity.not_evaluation", "The selected activity is not an evaluation.");

        var enrollments = await db.Enrollments.AsNoTracking()
            .Where(x => x.OfferingId == offering.Id && x.Status != EnrollmentStatus.Cancelled)
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync(ct);
        var enrollmentIds = enrollments.Select(x => x.Id).ToArray();
        var studentIds = enrollments.Select(x => x.StudentUserId).Distinct().ToArray();
        var students = await db.Users.AsNoTracking().Where(x => studentIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var sheets = await db.CourseSheets.AsNoTracking().Where(x => x.ActivityId == activity.Id).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray();
        var options = await db.CourseSheetOptions.AsNoTracking().Where(x => sheetIds.Contains(x.CourseSheetId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var attempts = await db.CourseActivityAttempts.AsNoTracking().Where(x => enrollmentIds.Contains(x.EnrollmentId) && x.CourseActivityId == activity.Id).ToDictionaryAsync(x => x.EnrollmentId, ct);
        var results = await db.CourseSheetResults.AsNoTracking().Where(x => enrollmentIds.Contains(x.EnrollmentId) && sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var resultIds = results.Select(x => x.Id).ToArray();
        var responses = await db.CourseSheetResponses.AsNoTracking().Where(x => resultIds.Contains(x.CourseSheetResultId)).ToListAsync(ct);

        var rows = enrollments.Select(enrollment =>
        {
            attempts.TryGetValue(enrollment.Id, out var attempt);
            var selectedIds = attempt?.SelectedQuestionIds().ToArray() ?? [];
            var selectedSheets = selectedIds.Length == 0
                ? sheets
                : selectedIds.Select(id => sheets.SingleOrDefault(sheet => sheet.Id == id)).Where(sheet => sheet is not null).Cast<CourseSheet>().ToList();
            var enrollmentResults = results.Where(result => result.EnrollmentId == enrollment.Id).ToDictionary(result => result.CourseSheetId);
            var questions = selectedSheets.Select((sheet, index) =>
            {
                enrollmentResults.TryGetValue(sheet.Id, out var result);
                var answerNames = result is null
                    ? string.Empty
                    : string.Join(", ", responses.Where(response => response.CourseSheetResultId == result.Id)
                        .Join(options, response => response.CourseSheetOptionId, option => option.Id, (_, option) => option.Name));
                return new TeacherEvaluationQuestionResultDto(sheet.Id, index + 1, sheet.Name, result?.Score ?? 0m, sheet.Score, result?.IsCorrect, result?.ElapsedSeconds, result?.SubmittedAtUtc, answerNames);
            }).ToArray();
            var student = students[enrollment.StudentUserId];
            return new TeacherEvaluationStudentResultDto(enrollment.Id, enrollment.StudentUserId, student.DisplayName, student.Email,
                attempt?.Status.ToString() ?? CourseActivityAttemptStatus.Pending.ToString(), attempt?.StartedAtUtc, attempt?.ExpiresAtUtc, attempt?.FinishedAtUtc,
                questions.Sum(question => question.Score), questions.Sum(question => question.MaximumScore), questions.Count(question => question.SubmittedAtUtc.HasValue), questions.Length, questions);
        }).ToArray();

        var submitted = rows.Where(x => x.AnsweredQuestions > 0).ToArray();
        var summary = GroupResultSummary(rows.Length, submitted.Select(x => x.Score), submitted.Count(x => x.FinishedAtUtc.HasValue));
        return new TeacherEvaluationResultsDto(session.Id, activity.Id, activity.Name, rows, summary);
    }

    public async Task<TeacherHomeworkResultsDto> GetHomeworkResultsAsync(Guid sessionId, Guid activityId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var offering = await db.CourseOfferings.AsNoTracking().SingleAsync(x => x.Id == session.OfferingId, ct);
        var activity = await ActivityForCourseAsync(activityId, offering.CourseId, ct);
        if (activity.ActivityType != CourseActivityTypes.Homework)
            throw new DomainException("course_activity.not_homework", "The selected activity is not homework.");

        var enrollments = await db.Enrollments.AsNoTracking()
            .Where(x => x.OfferingId == offering.Id && x.Status != EnrollmentStatus.Cancelled)
            .OrderBy(x => x.CreatedAtUtc)
            .ToListAsync(ct);
        var enrollmentIds = enrollments.Select(x => x.Id).ToArray();
        var studentIds = enrollments.Select(x => x.StudentUserId).Distinct().ToArray();
        var students = await db.Users.AsNoTracking().Where(x => studentIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var sheets = await db.CourseSheets.AsNoTracking().Where(x => x.ActivityId == activity.Id).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray();
        var submissions = await db.CourseHomeworkSubmissions.AsNoTracking()
            .Where(x => enrollmentIds.Contains(x.EnrollmentId) && sheetIds.Contains(x.CourseSheetId))
            .ToListAsync(ct);

        var rows = enrollments.Select(enrollment =>
        {
            var sheetRows = sheets.Select(sheet =>
            {
                var submission = submissions.SingleOrDefault(x => x.EnrollmentId == enrollment.Id && x.CourseSheetId == sheet.Id);
                return new TeacherHomeworkSheetResultDto(
                    sheet.Id, sheet.Name, sheet.Score, submission?.Status.ToString() ?? "Pending", submission?.Id,
                    submission?.FileName, submission?.ContentType, submission?.FileSize, submission?.SubmittedAtUtc,
                    submission?.ReviewedAtUtc, submission?.Score, submission?.Feedback);
            }).ToArray();
            var student = students[enrollment.StudentUserId];
            return new TeacherHomeworkStudentResultDto(
                enrollment.Id, enrollment.StudentUserId, student.DisplayName, student.Email,
                sheetRows.Where(x => x.Status == CourseHomeworkSubmissionStatus.Reviewed.ToString()).Sum(x => x.Score ?? 0m),
                sheetRows.Sum(x => x.MaximumScore),
                sheetRows.Count(x => x.SubmissionId.HasValue),
                sheetRows.Count(x => x.Status == CourseHomeworkSubmissionStatus.Reviewed.ToString()),
                sheetRows.Length,
                sheetRows);
        }).ToArray();

        var submitted = rows.Where(x => x.SubmittedSheets > 0).ToArray();
        var summary = GroupResultSummary(rows.Length, submitted.Select(x => x.Score), submitted.Count(x => x.TotalSheets > 0 && x.ReviewedSheets == x.TotalSheets));
        return new TeacherHomeworkResultsDto(session.Id, activity.Id, activity.Name, rows, summary);
    }

    private static ClassroomGroupResultSummaryDto GroupResultSummary(int registeredStudents, IEnumerable<decimal> submittedScores, int completedStudents)
    {
        var scores = submittedScores.ToArray();
        return new ClassroomGroupResultSummaryDto(
            registeredStudents,
            scores.Length,
            completedStudents,
            scores.Length == 0 ? 0m : decimal.Round(scores.Average(), 2),
            scores.Length == 0 ? null : scores.Max(),
            scores.Length == 0 ? null : scores.Min());
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> CreateSessionCourseModuleAsync(Guid sessionId, CreateCourseModuleRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var nextOrder = await db.CourseModules.CountAsync(x => x.CourseId == courseId, ct) + 1;
        var module = CourseModule.Create(courseId, request.Name, nextOrder, clock.UtcNow);
        var category = CourseCategory.Create(module.Id, "Categoría", string.Empty, 1);
        var activity = CourseActivity.Create(category.Id, "Tablero", string.Empty, CourseActivityTypes.Board, 0, null, 1);
        activity.SetVisibility(true);
        var sheet = CourseSheet.Create(activity.Id, "Hoja", string.Empty, null, 0, 1);
        db.CourseModules.Add(module);
        db.CourseCategories.Add(category);
        db.CourseActivities.Add(activity);
        db.CourseSheets.Add(sheet);
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateSessionCourseModuleAsync(Guid sessionId, Guid moduleId, UpdateCourseModuleRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var item = await db.CourseModules.SingleOrDefaultAsync(x => x.Id == moduleId && x.CourseId == courseId, ct) ?? throw new DomainException("course_module.not_found", "Module was not found.");
        item.Update(request.Name, item.SortOrder, request.Description);
        if (request.IsVisible is { } moduleVisibility) item.SetVisibility(moduleVisibility);
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteSessionCourseModuleAsync(Guid sessionId, Guid moduleId, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var module = await db.CourseModules.SingleOrDefaultAsync(x => x.Id == moduleId && x.CourseId == courseId, ct)
            ?? throw new DomainException("course_module.not_found", "Module was not found.");
        var categories = await db.CourseCategories.Where(x => x.ModuleId == moduleId).ToListAsync(ct);
        var categoryIds = categories.Select(x => x.Id).ToArray();
        var activities = await db.CourseActivities.Where(x => categoryIds.Contains(x.CategoryId)).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToArray();
        var sheets = await db.CourseSheets.Where(x => activityIds.Contains(x.ActivityId)).ToListAsync(ct);
        var remaining = await db.CourseModules.Where(x => x.CourseId == courseId && x.Id != moduleId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await RemoveContentDependentsAsync(activityIds, sheets.Select(x => x.Id).ToArray(), ct);
        db.CourseSheets.RemoveRange(sheets);
        db.CourseActivities.RemoveRange(activities);
        db.CourseCategories.RemoveRange(categories);
        db.CourseModules.Remove(module);
        await db.SaveChangesAsync(ct);
        await PersistModuleOrderAsync(courseId, remaining, ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> CreateSessionCourseCategoryAsync(Guid sessionId, Guid moduleId, CreateCourseCategoryRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        if (!await db.CourseModules.AnyAsync(x => x.Id == moduleId && x.CourseId == courseId, ct)) throw new DomainException("course_module.not_found", "Module was not found.");
        var nextOrder = await db.CourseCategories.CountAsync(x => x.ModuleId == moduleId, ct) + 1;
        var category = CourseCategory.Create(moduleId, request.Name, request.Description, nextOrder);
        var activity = CourseActivity.Create(category.Id, "Actividad", string.Empty, CourseActivityTypes.Board, 0, null, 1);
        var sheet = CourseSheet.Create(activity.Id, "Hoja", string.Empty, null, 0, 1);
        db.CourseCategories.Add(category); db.CourseActivities.Add(activity); db.CourseSheets.Add(sheet);
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateSessionCourseCategoryAsync(Guid sessionId, Guid categoryId, UpdateCourseCategoryRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var item = await (from category in db.CourseCategories join module in db.CourseModules on category.ModuleId equals module.Id where category.Id == categoryId && module.CourseId == courseId select category).SingleOrDefaultAsync(ct) ?? throw new DomainException("course_category.not_found", "Category was not found.");
        item.Update(request.Name, request.Description, item.SortOrder);
        if (request.IsVisible is { } categoryVisibility) item.SetVisibility(categoryVisibility);
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteSessionCourseCategoryAsync(Guid sessionId, Guid categoryId, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var category = await (from item in db.CourseCategories
                              join module in db.CourseModules on item.ModuleId equals module.Id
                              where item.Id == categoryId && module.CourseId == courseId
                              select item).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("course_category.not_found", "Category was not found.");
        var activities = await db.CourseActivities.Where(x => x.CategoryId == categoryId).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToArray();
        var sheets = await db.CourseSheets.Where(x => activityIds.Contains(x.ActivityId)).ToListAsync(ct);
        var remaining = await db.CourseCategories.Where(x => x.ModuleId == category.ModuleId && x.Id != categoryId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await RemoveContentDependentsAsync(activityIds, sheets.Select(x => x.Id).ToArray(), ct);
        db.CourseSheets.RemoveRange(sheets);
        db.CourseActivities.RemoveRange(activities);
        db.CourseCategories.Remove(category);
        await db.SaveChangesAsync(ct);
        await PersistCategoryOrderAsync(category.ModuleId, remaining, ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> CreateSessionCourseActivityAsync(Guid sessionId, Guid categoryId, CreateCourseActivityRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        if (!await CategoryBelongsToCourseAsync(categoryId, courseId, ct)) throw new DomainException("course_category.not_found", "Category was not found.");
        var nextOrder = await db.CourseActivities.CountAsync(x => x.CategoryId == categoryId, ct) + 1;
        var activity = CourseActivity.Create(categoryId, request.Name, request.Description, request.ActivityType, request.EstimatedMinutes, request.MaximumQuestions, nextOrder);
        var boardPgn = activity.ActivityType == CourseActivityTypes.Board ? CourseActivityTypes.NormalizeBoardPgn(request.BoardPgn) : null;
        var sheet = CourseSheet.Create(activity.Id, activity.ActivityType == CourseActivityTypes.Board ? "Tablero" : "Hoja", string.Empty, boardPgn, 0, 1);
        db.CourseActivities.Add(activity); db.CourseSheets.Add(sheet);
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateSessionCourseActivityAsync(Guid sessionId, Guid activityId, UpdateCourseActivityRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var item = await ActivityForCourseAsync(activityId, courseId, ct);
        var previousType = item.ActivityType;
        item.Update(request.Name, request.Description, request.ActivityType, request.EstimatedMinutes, request.MaximumQuestions, item.SortOrder);
        var primarySheet = await db.CourseSheets.Where(x => x.ActivityId == item.Id).OrderBy(x => x.SortOrder).FirstOrDefaultAsync(ct);
        if (item.ActivityType == CourseActivityTypes.Board)
        {
            var boardPgn = CourseActivityTypes.NormalizeBoardPgn(request.BoardPgn) ?? primarySheet?.Text1;
            if (primarySheet is null)
            {
                primarySheet = CourseSheet.Create(item.Id, "Tablero", string.Empty, boardPgn, 0, 1);
                db.CourseSheets.Add(primarySheet);
            }
            else primarySheet.Update("Tablero", string.Empty, boardPgn, 0, primarySheet.SortOrder, CourseSheetQuestionTypes.SingleChoice);
        }
        else if (previousType == CourseActivityTypes.Board && primarySheet is not null)
            primarySheet.Update("Hoja", string.Empty, null, 0, primarySheet.SortOrder, CourseSheetQuestionTypes.SingleChoice);
        if (request.IsVisible is { } activityVisibility) item.SetVisibility(activityVisibility);
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteSessionCourseActivityAsync(Guid sessionId, Guid activityId, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var activity = await ActivityForCourseAsync(activityId, courseId, ct);
        var sheets = await db.CourseSheets.Where(x => x.ActivityId == activityId).ToListAsync(ct);
        var remaining = await db.CourseActivities.Where(x => x.CategoryId == activity.CategoryId && x.Id != activityId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await RemoveContentDependentsAsync([activityId], sheets.Select(x => x.Id).ToArray(), ct);
        db.CourseSheets.RemoveRange(sheets);
        db.CourseActivities.Remove(activity);
        await db.SaveChangesAsync(ct);
        await PersistActivityOrderAsync(activity.CategoryId, remaining, ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> CreateSessionCourseSheetAsync(Guid sessionId, Guid activityId, CreateCourseSheetRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        _ = await ActivityForCourseAsync(activityId, courseId, ct);
        var nextOrder = await db.CourseSheets.CountAsync(x => x.ActivityId == activityId, ct) + 1;
        db.CourseSheets.Add(CourseSheet.Create(activityId, request.Name, request.Description, request.Text1, request.Score, nextOrder, CourseSheetQuestionTypes.Parse(request.QuestionType)));
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateSessionCourseSheetAsync(Guid sessionId, Guid sheetId, UpdateCourseSheetRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var item = await (from sheet in db.CourseSheets join activity in db.CourseActivities on sheet.ActivityId equals activity.Id join category in db.CourseCategories on activity.CategoryId equals category.Id join module in db.CourseModules on category.ModuleId equals module.Id where sheet.Id == sheetId && module.CourseId == courseId select sheet).SingleOrDefaultAsync(ct) ?? throw new DomainException("course_sheet.not_found", "Sheet was not found.");
        item.Update(request.Name, request.Description, request.Text1, request.Score, item.SortOrder, CourseSheetQuestionTypes.Parse(request.QuestionType));
        await db.SaveChangesAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteSessionCourseSheetAsync(Guid sessionId, Guid sheetId, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var sheet = await SheetForCourseAsync(sheetId, courseId, ct);
        var remaining = await db.CourseSheets.Where(x => x.ActivityId == sheet.ActivityId && x.Id != sheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await RemoveContentDependentsAsync([], [sheetId], ct);
        db.CourseSheets.Remove(sheet);
        await db.SaveChangesAsync(ct);
        await PersistSheetOrderAsync(sheet.ActivityId, remaining, ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<CourseMaterialAttachmentDto> AttachSessionCourseSheetMaterialAsync(Guid sessionId, Guid sheetId, AttachCourseMaterialRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var row = await (from sheet in db.CourseSheets
                         join activity in db.CourseActivities on sheet.ActivityId equals activity.Id
                         join category in db.CourseCategories on activity.CategoryId equals category.Id
                         join module in db.CourseModules on category.ModuleId equals module.Id
                         where sheet.Id == sheetId && module.CourseId == courseId && activity.ActivityType == CourseActivityTypes.Homework
                         select sheet).SingleOrDefaultAsync(ct) ?? throw new DomainException("homework.sheet_not_found", "The homework sheet was not found.");
        row.SetAttachment(request.FileKey, request.FileName, request.ContentType, request.FileSize);
        await db.SaveChangesAsync(ct);
        return new CourseMaterialAttachmentDto(row.AttachmentFileName!, row.AttachmentContentType!, row.AttachmentSize!.Value);
    }

    public async Task<HomeworkFileReferenceDto> GetSessionCourseMaterialFileAsync(Guid sessionId, Guid sheetId, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        var file = await (from sheet in db.CourseSheets.AsNoTracking()
                          join activity in db.CourseActivities.AsNoTracking() on sheet.ActivityId equals activity.Id
                          join category in db.CourseCategories.AsNoTracking() on activity.CategoryId equals category.Id
                          join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id
                          where sheet.Id == sheetId && module.CourseId == courseId && activity.ActivityType == CourseActivityTypes.Homework
                                && sheet.AttachmentPath != null && sheet.AttachmentFileName != null && sheet.AttachmentContentType != null
                          select new HomeworkFileReferenceDto(sheet.AttachmentPath!, sheet.AttachmentFileName!, sheet.AttachmentContentType!)).SingleOrDefaultAsync(ct);
        return file ?? throw new DomainException("homework.material_not_found", "The homework material was not found.");
    }

    public async Task<IReadOnlyCollection<TeacherHomeworkSubmissionDto>> ListHomeworkSubmissionsAsync(Guid sessionId, Guid sheetId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var courseId = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.CourseId).SingleAsync(ct);
        var rows = await (from submission in db.CourseHomeworkSubmissions.AsNoTracking()
                          join enrollment in db.Enrollments.AsNoTracking() on submission.EnrollmentId equals enrollment.Id
                          join student in db.Users.AsNoTracking() on enrollment.StudentUserId equals student.Id
                          join sheet in db.CourseSheets.AsNoTracking() on submission.CourseSheetId equals sheet.Id
                          join activity in db.CourseActivities.AsNoTracking() on sheet.ActivityId equals activity.Id
                          join category in db.CourseCategories.AsNoTracking() on activity.CategoryId equals category.Id
                          join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id
                          where enrollment.OfferingId == session.OfferingId && module.CourseId == courseId && submission.CourseSheetId == sheetId && activity.ActivityType == CourseActivityTypes.Homework
                          orderby submission.SubmittedAtUtc
                          select new { Submission = submission, Enrollment = enrollment, Student = student }).ToListAsync(ct);
        return rows.Select(x => TeacherHomeworkDto(x.Submission, x.Enrollment, x.Student)).ToArray();
    }

    public async Task<HomeworkFileReferenceDto> GetHomeworkSubmissionFileAsync(Guid sessionId, Guid submissionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var courseId = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.CourseId).SingleAsync(ct);
        var file = await (from submission in db.CourseHomeworkSubmissions.AsNoTracking()
                          join enrollment in db.Enrollments.AsNoTracking() on submission.EnrollmentId equals enrollment.Id
                          join sheet in db.CourseSheets.AsNoTracking() on submission.CourseSheetId equals sheet.Id
                          join activity in db.CourseActivities.AsNoTracking() on sheet.ActivityId equals activity.Id
                          join category in db.CourseCategories.AsNoTracking() on activity.CategoryId equals category.Id
                          join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id
                          where submission.Id == submissionId && enrollment.OfferingId == session.OfferingId && module.CourseId == courseId && activity.ActivityType == CourseActivityTypes.Homework
                          select new HomeworkFileReferenceDto(submission.FileKey, submission.FileName, submission.ContentType)).SingleOrDefaultAsync(ct);
        return file ?? throw new DomainException("homework.submission_not_found", "The homework submission was not found.");
    }

    public async Task<TeacherHomeworkSubmissionDto> ReviewHomeworkSubmissionAsync(Guid sessionId, Guid submissionId, ReviewHomeworkRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var courseId = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.CourseId).SingleAsync(ct);
        var row = await (from submission in db.CourseHomeworkSubmissions
                         join enrollment in db.Enrollments on submission.EnrollmentId equals enrollment.Id
                         join student in db.Users on enrollment.StudentUserId equals student.Id
                         join sheet in db.CourseSheets on submission.CourseSheetId equals sheet.Id
                         join activity in db.CourseActivities on sheet.ActivityId equals activity.Id
                         join category in db.CourseCategories on activity.CategoryId equals category.Id
                         join module in db.CourseModules on category.ModuleId equals module.Id
                         where submission.Id == submissionId && enrollment.OfferingId == session.OfferingId && module.CourseId == courseId && activity.ActivityType == CourseActivityTypes.Homework
                         select new { Submission = submission, Enrollment = enrollment, Student = student, Sheet = sheet }).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("homework.submission_not_found", "The homework submission was not found.");
        if (request.Score.HasValue && row.Sheet.Score > 0 && request.Score.Value > row.Sheet.Score)
            throw new DomainException("homework.score_exceeds_maximum", "The homework score exceeds the sheet maximum.");
        row.Submission.Review(teacherUserId, request.Score, request.Feedback, clock.UtcNow);
        var notification = UserNotification.Create(row.Enrollment.StudentUserId, "homework.reviewed", "Tu tarea fue revisada", "El docente revisó tu entrega.", "/academias", clock.UtcNow);
        db.UserNotifications.Add(notification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        return TeacherHomeworkDto(row.Submission, row.Enrollment, row.Student);
    }

    private static TeacherHomeworkSubmissionDto TeacherHomeworkDto(CourseHomeworkSubmission submission, Enrollment enrollment, Chess.Domain.Identity.UserAccount student) =>
        new(submission.Id, enrollment.Id, enrollment.StudentUserId, student.DisplayName, student.Email, submission.Status.ToString(), submission.FileName, submission.ContentType, submission.FileSize, submission.SubmittedAtUtc, submission.ReviewedAtUtc, submission.Score, submission.Feedback);

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> CreateSessionCourseSheetOptionAsync(Guid sessionId, Guid sheetId, CreateCourseSheetOptionRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        _ = await SheetForCourseAsync(sheetId, courseId, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var target = Math.Clamp(request.SortOrder, 1, options.Count + 1);
        var item = CourseSheetOption.Create(sheetId, request.Name, request.Description, request.IsCorrect, target);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearOptionOrderAsync(sheetId, ct);
        options.Insert(target - 1, item);
        db.CourseSheetOptions.Add(item);
        for (var index = 0; index < options.Count; index++)
        {
            if (options[index] == item) continue;
            options[index].SetSortOrder(index + 1);
            db.Entry(options[index]).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> UpdateSessionCourseSheetOptionAsync(Guid sessionId, Guid sheetId, Guid optionId, UpdateCourseSheetOptionRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        _ = await SheetForCourseAsync(sheetId, courseId, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = options.SingleOrDefault(x => x.Id == optionId) ?? throw new DomainException("course_sheet_option.not_found", "Sheet option was not found.");
        var ordered = options.Where(x => x.Id != optionId).ToList();
        var target = Math.Clamp(request.SortOrder, 1, options.Count);
        item.Update(request.Name, request.Description, request.IsCorrect, target);
        ordered.Insert(target - 1, item);
        await PersistOptionOrderAsync(sheetId, ordered, ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> ReorderSessionCourseSheetOptionsAsync(Guid sessionId, Guid sheetId, ReorderCourseSheetOptionsRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        _ = await SheetForCourseAsync(sheetId, courseId, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).ToListAsync(ct);
        var requested = request.OptionIds?.ToArray() ?? [];
        if (requested.Length != options.Count || requested.Distinct().Count() != options.Count || requested.Any(id => options.All(x => x.Id != id)))
            throw new DomainException("course_sheet_option.invalid_order", "The order must contain every option exactly once.");
        await PersistOptionOrderAsync(sheetId, requested.Select(id => options.Single(x => x.Id == id)).ToList(), ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<IReadOnlyCollection<CourseContentModuleDto>> DeleteSessionCourseSheetOptionAsync(Guid sessionId, Guid sheetId, Guid optionId, Guid teacherUserId, CancellationToken ct)
    {
        var courseId = await CourseIdForTeacherSessionAsync(sessionId, teacherUserId, ct);
        _ = await SheetForCourseAsync(sheetId, courseId, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = options.SingleOrDefault(x => x.Id == optionId) ?? throw new DomainException("course_sheet_option.not_found", "Sheet option was not found.");
        if (await db.CourseSheetResponses.AnyAsync(x => x.CourseSheetOptionId == optionId, ct))
            throw new DomainException("course_sheet_option.has_results", "An option with student results cannot be deleted.");
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        db.CourseSheetOptions.Remove(item);
        await db.SaveChangesAsync(ct);
        await PersistOptionOrderAsync(sheetId, options.Where(x => x.Id != optionId).ToList(), ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await CourseContentAsync(courseId, ct);
    }

    public async Task<CourseActivityDto> SetCourseActivityVisibilityAsync(Guid sessionId, Guid activityId, UpdateCourseActivityVisibilityRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var courseId = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.CourseId).SingleAsync(ct);
        var activity = await (from item in db.CourseActivities
                              join category in db.CourseCategories.AsNoTracking() on item.CategoryId equals category.Id
                              join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id
                              where item.Id == activityId && module.CourseId == courseId
                              select item).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("course_activity.not_found", "Activity was not found.");
        activity.SetVisibility(request.IsVisible);
        db.Entry(activity).Property(x => x.IsVisible).IsModified = true;
        await db.SaveChangesAsync(ct);
        await PublishCourseVisibilityAsync(courseId, activity.Id, activity.IsVisible, ct);
        return new CourseActivityDto(activity.Id, activity.Name, activity.Description, activity.ActivityType, activity.EstimatedMinutes, activity.MaximumQuestions, activity.SortOrder, activity.IsVisible, Array.Empty<CourseSheetDto>());
    }
    public async Task<TeacherClassroomSessionDto> ChangeSessionStatusAsync(Guid sessionId, bool open, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (open && session.Status == ClassroomStatus.Open) return Map(await Query(teacherUserId, sessionId).SingleAsync(ct));
        if (!open && session.Status == ClassroomStatus.Closed) return Map(await Query(teacherUserId, sessionId).SingleAsync(ct));
        var notifications = Array.Empty<UserNotification>();
        if (open)
        {
            var offering = await db.CourseOfferings.SingleAsync(item => item.Id == session.OfferingId, ct);
            if (offering.ClassroomMode == OfferingClassroomMode.Free && offering.ClassroomAvailableFromUtc is { } availableFrom && clock.UtcNow < availableFrom)
                throw new DomainException("classroom.not_available_yet", "The free classroom is not available yet.");
            if (session.Status == ClassroomStatus.Closed)
            {
                var active = await db.ClassroomSessions.SingleOrDefaultAsync(item =>
                    item.OfferingId == session.OfferingId &&
                    item.TeacherUserId == teacherUserId &&
                    item.Status == ClassroomStatus.Open, ct);
                if (active is not null) return Map(await Query(teacherUserId, active.Id).SingleAsync(ct));

                var scheduled = await db.ClassroomSessions
                    .Where(item => item.OfferingId == session.OfferingId && item.TeacherUserId == teacherUserId && item.Status == ClassroomStatus.Scheduled)
                    .OrderBy(item => item.StartsAtUtc)
                    .FirstOrDefaultAsync(ct);
                if (scheduled is not null)
                {
                    session = scheduled;
                }
                else
                {
                    var usedSessions = await db.ClassroomSessions.CountAsync(item => item.OfferingId == offering.Id && item.Status != ClassroomStatus.Cancelled, ct);
                    if (usedSessions >= offering.SessionCount)
                        throw new DomainException("classroom.session_limit", "The offering has no remaining classroom sessions.");
                    var startsAt = clock.UtcNow;
                    var duration = session.EndsAtUtc - session.StartsAtUtc;
                    if (duration <= TimeSpan.Zero || duration > TimeSpan.FromHours(12)) duration = TimeSpan.FromHours(1);
                    session = ClassroomSession.Create(session.AcademyId, session.OfferingId, teacherUserId, startsAt, startsAt.Add(duration), jitsi.Value.Domain);
                    db.ClassroomSessions.Add(session);
                }
            }
            session.Open();
            var students = await db.Enrollments.AsNoTracking().Where(x => x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active && x.AvailableSessions > 0).Select(x => new { x.Id, x.StudentUserId }).ToListAsync(ct);
            notifications = students.Select(student => UserNotification.Create(student.StudentUserId, "classroom.open", "Marca tu asistencia", "El docente ya inició la sesión. Confirma tu asistencia para ingresar al aula.", $"/academias/aula/{student.Id}", clock.UtcNow)).ToArray();
            db.UserNotifications.AddRange(notifications);
            db.NotificationOutboxMessages.AddRange(notifications.Select(notification => NotificationOutboxMessage.Create(notification, clock.UtcNow)));
        }
        else
        {
            session.Close();
            var activeAttendances = await db.ClassroomAttendances.Where(x => x.ClassroomSessionId == session.Id && x.LeftAtUtc == null).ToListAsync(ct);
            foreach (var attendance in activeAttendances) { attendance.ClearModeration(clock.UtcNow); attendance.Leave(clock.UtcNow); }
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
            if ((open && durable.Status == ClassroomStatus.Open) || (!open && durable.Status == ClassroomStatus.Closed))
                return Map(await Query(teacherUserId, sessionId).SingleAsync(ct));
            throw new DomainException("classroom.concurrent_update", "The classroom changed while its status was being saved.");
        }
        if (!open)
        {
            await realtime.PublishTransmissionStatusUpdatedAsync(TransmissionChange(session), ct);
            await realtime.PublishSessionStatusUpdatedAsync(new ClassroomSessionStatusChangedDto(session.Id, ClassroomStatus.Closed.ToString(), clock.UtcNow), ct);
        }
        return Map(await Query(teacherUserId, session.Id).SingleAsync(ct));
    }
    public async Task<TeacherClassroomSessionDto> ChangeTransmissionStatusAsync(Guid sessionId, bool active, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.IsTransmissionActive == active) return Map(await Query(teacherUserId, sessionId).SingleAsync(ct));
        if (active) session.StartTransmission(clock.UtcNow); else session.EndTransmission(clock.UtcNow);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
            if (durable.IsTransmissionActive == active) return Map(await Query(teacherUserId, sessionId).SingleAsync(ct));
            throw new DomainException("classroom.transmission_concurrent_update", "The classroom transmission changed while its status was being saved.");
        }
        await realtime.PublishTransmissionStatusUpdatedAsync(TransmissionChange(session), ct);
        return Map(await Query(teacherUserId, sessionId).SingleAsync(ct));
    }
    public async Task<ClassroomBoardDto> GetClassroomBoardAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        return await BoardDtoAsync(session, ct);
    }
    public async Task<ClassroomBoardSynchronizationDto> SynchronizeClassroomBoardAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        EnsureBoardOpen(session);
        var synchronizedAtUtc = clock.UtcNow;
        var result = new ClassroomBoardSynchronizationDto(
            Guid.NewGuid(),
            synchronizedAtUtc,
            await BoardDtoAsync(session, ct),
            await AnnotationsAsync(session, ct));
        await realtime.PublishBoardSynchronizedAsync(result, ct);
        return result;
    }
    public async Task<ClassroomBoardDto> MakeClassroomBoardMoveAsync(Guid sessionId, MakeClassroomBoardMoveRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status != ClassroomStatus.Open)
            throw new DomainException("classroom.board_not_open", "The classroom must be open to move the board.");
        session.EnsureCanMoveBoard(teacherUserId);
        if (session.CurrentPgn is not null && !string.Equals(session.PgnSelectedPath, rulesEngine.LoadPgn(session.CurrentPgn, session.PgnInitialFen).SelectedPath, StringComparison.Ordinal))
            throw new DomainException("classroom.pgn_branch_move_requires_tree", "La continuación de una variante debe guardarse como árbol PGN.");

        var move = rulesEngine.ApplyMove(session.CurrentFen, request.From, request.To, request.Promotion);
        session.ApplyBoardMove(request.ExpectedRevision, move.FenAfter, request.From, request.To, move.San);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = await BoardDtoAsync(session, ct);
        await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct);
        return board;
    }

    public async Task<ClassroomBoardDto> AssignClassroomBoardControllerAsync(Guid sessionId, AssignClassroomBoardControllerRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var role = (request.Role ?? string.Empty).Trim().ToLowerInvariant();
        if (role == "trainer") session.AssignBoardToTeacher(request.ExpectedRevision);
        else
        {
            if (role is not ("white" or "black") || request.StudentUserId is not Guid studentUserId)
                throw new DomainException("classroom.board_controller_invalid", "Selecciona un alumno y un color válidos.");
            var isActiveParticipant = await (from enrollment in db.Enrollments.AsNoTracking()
                                             join attendance in db.ClassroomAttendances.AsNoTracking() on enrollment.StudentUserId equals attendance.StudentUserId
                                             where enrollment.OfferingId == session.OfferingId && enrollment.StudentUserId == studentUserId && enrollment.Status == EnrollmentStatus.Active
                                                   && attendance.ClassroomSessionId == session.Id && attendance.JoinedAtUtc != null && attendance.LeftAtUtc == null
                                             select enrollment.Id).AnyAsync(ct);
            if (!isActiveParticipant) throw new DomainException("classroom.board_controller_not_present", "El alumno debe estar presente en el aula para recibir piezas.");
            session.AssignBoardColor(role, studentUserId, request.ExpectedRevision);
        }
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = await BoardDtoAsync(session, ct);
        await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct);
        return board;
    }

    public async Task<ClassroomBoardDto> LoadClassroomBoardFenAsync(Guid sessionId, LoadClassroomBoardFenRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status is not (ClassroomStatus.Scheduled or ClassroomStatus.Open))
            throw new DomainException("classroom.board_not_available", "The classroom board is no longer available for editing.");

        var normalizedFen = ClassroomFen.Normalize(request.Fen);
        if (!rulesEngine.IsValidFen(normalizedFen))
            throw new DomainException("classroom.invalid_fen", "El FEN no representa una posición de ajedrez válida.");
        session.LoadBoardFen(request.ExpectedRevision, normalizedFen);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = await BoardDtoAsync(session, ct);
        if (session.Status == ClassroomStatus.Open) await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct);
        return board;
    }

    public async Task<ClassroomBoardDto> LoadClassroomBoardPgnAsync(Guid sessionId, LoadClassroomBoardPgnRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status is not (ClassroomStatus.Scheduled or ClassroomStatus.Open)) throw new DomainException("classroom.board_not_available", "The classroom board is no longer available for editing.");
        if (await db.ClassroomRecordings.AsNoTracking().AnyAsync(item => item.ClassroomSessionId == session.Id && item.Status == ClassroomRecordingStatus.Recording, ct))
            throw new DomainException("classroom.pgn_recording_active", "Primero debe detener la grabación.");
        var parsed = rulesEngine.LoadPgn(request.Pgn);
        var selectedPath = request.SelectedPath?.Trim() ?? parsed.SelectedPath ?? "root";
        var selectedNode = parsed.Nodes?.SingleOrDefault(item => item.Path == selectedPath) ?? throw new DomainException("classroom.invalid_pgn_node", "La jugada seleccionada no existe.");
        session.LoadBoardPgn(request.ExpectedRevision, parsed.Pgn, parsed.InitialFen, selectedNode.Fen, selectedPath, parsed.MainlineMoves.Count, parsed.VariationCount);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = await BoardDtoAsync(session, ct);
        if (session.Status == ClassroomStatus.Open) await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct);
        return board;
    }

    public async Task<ClassroomBoardDto> SelectClassroomBoardPgnNodeAsync(Guid sessionId, SelectClassroomBoardPgnNodeRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status is not (ClassroomStatus.Scheduled or ClassroomStatus.Open) || string.IsNullOrWhiteSpace(session.CurrentPgn)) throw new DomainException("classroom.board_not_available", "The classroom PGN is not available.");
        var parsed = rulesEngine.LoadPgn(session.CurrentPgn, session.PgnInitialFen);
        var node = parsed.Nodes?.SingleOrDefault(item => item.Path == request.NodePath.Trim()) ?? throw new DomainException("classroom.invalid_pgn_node", "La jugada seleccionada no existe.");
        session.SelectBoardPgnNode(request.ExpectedRevision, node.Path, node.Fen);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = await BoardDtoAsync(session, ct); if (session.Status == ClassroomStatus.Open) await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct); return board;
    }

    private async Task<ClassroomBoardDto> BoardDtoAsync(ClassroomSession session, CancellationToken ct)
    {
        var ids = new[] { session.TeacherUserId, session.EffectiveWhiteControllerUserId, session.EffectiveBlackControllerUserId }.Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.DisplayName, ct);
        var teacherName = names.GetValueOrDefault(session.TeacherUserId, "Docente");
        return new(session.Id, session.CurrentFen, session.BoardRevision, session.LastMoveFrom, session.LastMoveTo, session.CurrentPgn, session.PgnInitialFen, session.PgnMainlineMoveCount, session.PgnVariationCount, session.PgnSelectedPath,
            session.TeacherUserId, teacherName,
            session.EffectiveWhiteControllerUserId, names.GetValueOrDefault(session.EffectiveWhiteControllerUserId, teacherName),
            session.EffectiveBlackControllerUserId, names.GetValueOrDefault(session.EffectiveBlackControllerUserId, teacherName));
    }

    public async Task<ClassroomBoardAnnotationsDto> GetClassroomBoardAnnotationsAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        return await AnnotationsAsync(session, ct);
    }

    public async Task<ClassroomBoardAnnotationsDto> CreateClassroomBoardAnnotationAsync(Guid sessionId, CreateClassroomBoardAnnotationRequest request, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        EnsureBoardOpen(session);
        var candidate = ClassroomBoardAnnotation.Create(session.Id, teacherUserId, request.Kind, request.FromSquare, request.ToSquare, request.Color, clock.UtcNow);
        var existing = await db.ClassroomBoardAnnotations.Where(x => x.ClassroomSessionId == session.Id && x.Kind == candidate.Kind && x.FromSquare == candidate.FromSquare && x.ToSquare == candidate.ToSquare).ToListAsync(ct);
        session.ApplyAnnotationChange(request.ExpectedRevision);
        if (existing.Count > 0) db.ClassroomBoardAnnotations.RemoveRange(existing);
        if (!existing.Any(x => x.Color == candidate.Color)) db.ClassroomBoardAnnotations.Add(candidate);
        var result = await SaveAndPublishAnnotationsAsync(session, ct);
        return result;
    }

    public async Task<ClassroomBoardAnnotationsDto> DeleteClassroomBoardAnnotationAsync(Guid sessionId, Guid annotationId, long expectedRevision, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        EnsureBoardOpen(session);
        var annotation = await db.ClassroomBoardAnnotations.SingleOrDefaultAsync(x => x.Id == annotationId && x.ClassroomSessionId == session.Id, ct) ?? throw new DomainException("classroom.annotation_not_found", "The classroom annotation was not found.");
        session.ApplyAnnotationChange(expectedRevision);
        db.ClassroomBoardAnnotations.Remove(annotation);
        return await SaveAndPublishAnnotationsAsync(session, ct);
    }

    public async Task<ClassroomBoardAnnotationsDto> ClearClassroomBoardAnnotationsAsync(Guid sessionId, long expectedRevision, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        EnsureBoardOpen(session);
        session.ApplyAnnotationChange(expectedRevision);
        db.ClassroomBoardAnnotations.RemoveRange(await db.ClassroomBoardAnnotations.Where(x => x.ClassroomSessionId == session.Id && x.Color != "gold").ToListAsync(ct));
        return await SaveAndPublishAnnotationsAsync(session, ct);
    }

    private static void EnsureBoardOpen(ClassroomSession session)
    {
        if (session.Status != ClassroomStatus.Open) throw new DomainException("classroom.board_not_open", "The classroom must be open to annotate the board.");
    }

    private async Task<ClassroomBoardAnnotationsDto> SaveAndPublishAnnotationsAsync(ClassroomSession session, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.annotation_conflict", "The classroom board annotations have changed."); }
        var result = await AnnotationsAsync(session, ct);
        await realtime.PublishBoardAnnotationsUpdatedAsync(result, clock.UtcNow, ct);
        return result;
    }

    private async Task<ClassroomBoardAnnotationsDto> AnnotationsAsync(ClassroomSession session, CancellationToken ct)
    {
        var annotations = await db.ClassroomBoardAnnotations.AsNoTracking().Where(x => x.ClassroomSessionId == session.Id).OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).Select(x => new ClassroomBoardAnnotationDto(x.Id, x.Kind.ToString(), x.FromSquare, x.ToSquare, x.Color, x.AuthorUserId, x.CreatedAtUtc)).ToArrayAsync(ct);
        return new ClassroomBoardAnnotationsDto(session.Id, session.AnnotationRevision, annotations);
    }

    public async Task<IReadOnlyCollection<TeacherEnrollmentDto>> ListSessionStudentsAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        return await (from enrollment in db.Enrollments.AsNoTracking()
                      join student in db.Users.AsNoTracking() on enrollment.StudentUserId equals student.Id
                      where enrollment.OfferingId == session.OfferingId && enrollment.Status == EnrollmentStatus.Active && student.IsActive
                      orderby student.DisplayName
                      select new TeacherEnrollmentDto(student.Id, student.DisplayName, student.Email, enrollment.AvailableSessions)).ToListAsync(ct);
    }

    public async Task<IReadOnlyCollection<ClassroomAttendanceDto>> ListAttendanceAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var rows = await (from attendance in db.ClassroomAttendances.AsNoTracking()
                          join student in db.Users.AsNoTracking() on attendance.StudentUserId equals student.Id
                          where attendance.ClassroomSessionId == sessionId
                          orderby attendance.JoinedAtUtc
                          select new { Attendance = attendance, StudentName = student.DisplayName, StudentEmail = student.Email }).ToListAsync(ct);
        return rows.Select(row => ClassroomAttendanceDtoMapper.Map(row.Attendance, session.StartsAtUtc, row.StudentName, row.StudentEmail)).ToArray();
    }

    public Task<ClassroomAttendanceDto> RegisterAttendanceAsync(Guid sessionId, Guid studentUserId, Guid teacherUserId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => RegisterAttendanceCoreAsync(sessionId, studentUserId, teacherUserId, ct), ct);

    private async Task<ClassroomAttendanceDto> RegisterAttendanceCoreAsync(Guid sessionId, Guid studentUserId, Guid teacherUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status != ClassroomStatus.Open)
            throw new DomainException("attendance.classroom_not_open", "The classroom is not open.");

        var student = await db.Users.SingleOrDefaultAsync(x => x.Id == studentUserId && x.IsActive, ct)
            ?? throw new DomainException("attendance.student_not_found", "Student was not found.");
        var existing = await db.ClassroomAttendances.SingleOrDefaultAsync(x => x.ClassroomSessionId == sessionId && x.StudentUserId == studentUserId, ct);
        if (existing is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return ClassroomAttendanceDtoMapper.Map(existing, session.StartsAtUtc, student.DisplayName, student.Email);
        }

        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.OfferingId == session.OfferingId && x.StudentUserId == studentUserId && x.Status == EnrollmentStatus.Active, ct)
            ?? throw new DomainException("attendance.enrollment_not_found", "The student has no active enrollment in this offering.");
        var isFreeCourse = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.Amount == 0m).SingleAsync(ct);
        if (!isFreeCourse && enrollment.AvailableSessions < 1)
            throw new DomainException("enrollment.no_available_sessions", "No cuenta con sesiones disponibles para este grupo. Por favor, comuníquese con soporte.");
        if (!isFreeCourse) enrollment.ConsumeSession();
        var attendance = ClassroomAttendance.Join(sessionId, studentUserId, clock.UtcNow);
        db.ClassroomAttendances.Add(attendance);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsAttendanceAlreadyJoined(exception))
        {
            db.ChangeTracker.Clear();
            var persisted = await db.ClassroomAttendances.AsNoTracking().SingleOrDefaultAsync(x => x.ClassroomSessionId == sessionId && x.StudentUserId == studentUserId, ct);
            if (persisted is null) throw;
            if (transaction is not null) await transaction.CommitAsync(ct);
            return ClassroomAttendanceDtoMapper.Map(persisted, session.StartsAtUtc, student.DisplayName, student.Email);
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return ClassroomAttendanceDtoMapper.Map(attendance, session.StartsAtUtc, student.DisplayName, student.Email, true);
    }

    public async Task<IReadOnlyCollection<ClassroomMessageDto>> ListMessagesAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        _ = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        return await MessageQuery(sessionId).ToListAsync(ct);
    }

    public async Task<ClassroomMessageDto> SendMessageAsync(Guid sessionId, SendClassroomMessageRequest request, Guid teacherUserId, CancellationToken ct)
    {
        (Guid ClassroomSessionId, Guid MessageId, bool Created) persisted;
        try
        {
            persisted = await RetrySqlDeadlockAsync(() => SendMessageCoreAsync(sessionId, request, teacherUserId, ct), ct);
        }
        catch (DbUpdateException exception) when (request.CommandId.HasValue && IsDuplicateMessageCommand(exception))
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomMessages.AsNoTracking().SingleOrDefaultAsync(message => message.ClassroomSessionId == sessionId && message.SenderUserId == teacherUserId && message.CommandId == request.CommandId, ct);
            if (durable is null) throw;
            persisted = (durable.ClassroomSessionId, durable.Id, false);
        }
        var result = await MessageQuery(persisted.ClassroomSessionId, persisted.MessageId).SingleAsync(ct);
        if (persisted.Created) await realtime.PublishMessageAsync(result, ct);
        return result;
    }

    private async Task<(Guid ClassroomSessionId, Guid MessageId, bool Created)> SendMessageCoreAsync(Guid sessionId, SendClassroomMessageRequest request, Guid teacherUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status is ClassroomStatus.Closed or ClassroomStatus.Cancelled)
            throw new DomainException("classroom_message.classroom_closed", "The classroom is closed and no longer accepts messages.");
        messageModeration.EnsureAllowed(request.Body);
        if (request.CommandId is Guid commandId)
        {
            var existing = await db.ClassroomMessages.AsNoTracking().SingleOrDefaultAsync(message => message.ClassroomSessionId == session.Id && message.SenderUserId == teacherUserId && message.CommandId == commandId, ct);
            if (existing is not null)
            {
                if (transaction is not null) await transaction.CommitAsync(ct);
                return (existing.ClassroomSessionId, existing.Id, false);
            }
        }
        var message = ClassroomMessage.Create(session.Id, teacherUserId, request.Body, clock.UtcNow, request.CommandId, request.AttachmentKey, request.AttachmentFileName, request.AttachmentContentType);
        db.ClassroomMessages.Add(message);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return (session.Id, message.Id, true);
    }

    public async Task<IReadOnlyCollection<ClassroomAssignmentDto>> ListAssignmentsAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        _ = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var rows = await (from assignment in db.ClassroomAssignments.AsNoTracking()
                      join puzzle in db.Puzzles.AsNoTracking() on assignment.PuzzleId equals puzzle.Id into puzzleRows
                      from puzzle in puzzleRows.DefaultIfEmpty()
                      where assignment.ClassroomSessionId == sessionId
                      orderby assignment.DueAtUtc, assignment.PuzzleNameSnapshot
                      select new { Assignment = assignment, Puzzle = puzzle }).ToListAsync(ct);
        var criteria = await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => rows.Select(row => row.Assignment.Id).Contains(x.ClassroomAssignmentId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        return rows.Select(row => AssignmentDto(row.Assignment, row.Puzzle?.Code ?? string.Empty, row.Puzzle?.Name ?? string.Empty, CriteriaFor(criteria, row.Assignment.Id))).ToArray();
    }

    public async Task<IReadOnlyCollection<ClassroomAssignmentAttemptResultDto>> ListAssignmentAttemptsAsync(Guid sessionId, Guid assignmentId, Guid teacherUserId, CancellationToken ct)
    {
        _ = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var assignment = await db.ClassroomAssignments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assignmentId && x.ClassroomSessionId == sessionId, ct)
            ?? throw new DomainException("assignment.not_found", "Assignment was not found.");
        var rows = await (from attempt in db.ClassroomAssignmentAttempts.AsNoTracking()
                      join student in db.Users.AsNoTracking() on attempt.StudentUserId equals student.Id
                      where attempt.ClassroomAssignmentId == assignmentId
                      orderby student.DisplayName, attempt.AttemptNumber
                      select new { Attempt = attempt, student.DisplayName, student.Email }).ToListAsync(ct);
        var criteria = await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var scores = await db.ClassroomAssignmentAttemptRubricScores.AsNoTracking().Where(x => rows.Select(row => row.Attempt.Id).Contains(x.ClassroomAssignmentAttemptId)).ToListAsync(ct);
        return rows.Select(row => AttemptResultDto(row.Attempt, assignment, row.DisplayName, row.Email, criteria, scores)).ToArray();
    }
    public async Task<ClassroomAssignmentGradeSummaryDto> GetAssignmentGradeSummaryAsync(Guid sessionId, Guid assignmentId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (!await db.ClassroomAssignments.AsNoTracking().AnyAsync(item => item.Id == assignmentId && item.ClassroomSessionId == session.Id, ct)) throw new DomainException("assignment.not_found", "Assignment was not found.");
        var studentIds = await db.Enrollments.AsNoTracking().Where(item => item.OfferingId == session.OfferingId && item.Status == EnrollmentStatus.Active).Select(item => item.StudentUserId).ToArrayAsync(ct);
        var attempts = await db.ClassroomAssignmentAttempts.AsNoTracking().Where(item => item.ClassroomAssignmentId == assignmentId && studentIds.Contains(item.StudentUserId)).ToArrayAsync(ct);
        var latest = attempts.GroupBy(item => item.StudentUserId).Select(group => group.OrderByDescending(item => item.SubmittedAtUtc).ThenByDescending(item => item.AttemptNumber).First()).ToArray();
        var scores = latest.Select(item => item.Score).ToArray();
        return new ClassroomAssignmentGradeSummaryDto(assignmentId, studentIds.Length, latest.Length, attempts.Where(item => item.IsCorrect).Select(item => item.StudentUserId).Distinct().Count(), scores.Length == 0 ? 0m : decimal.Round(scores.Average(), 2), scores.Length == 0 ? null : scores.Max(), scores.Length == 0 ? null : scores.Min());
    }

    public async Task<ClassroomExerciseResultsDto> PublishExerciseResultsAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var assignments = await db.ClassroomAssignments.AsNoTracking().Where(x => x.ClassroomSessionId == sessionId).OrderBy(x => x.StartsAtUtc).ThenBy(x => x.Id).ToArrayAsync(ct);
        if (assignments.Length == 0) throw new DomainException("classroom_results.no_assignments", "Aún no se asignan ejercicios.");
        var students = await (from enrollment in db.Enrollments.AsNoTracking()
                              join user in db.Users.AsNoTracking() on enrollment.StudentUserId equals user.Id
                              where enrollment.OfferingId == session.OfferingId && enrollment.Status == EnrollmentStatus.Active
                              select new { enrollment.StudentUserId, user.DisplayName }).ToArrayAsync(ct);
        var assignmentIds = assignments.Select(x => x.Id).ToArray();
        var attempts = await db.ClassroomAssignmentAttempts.AsNoTracking().Where(x => assignmentIds.Contains(x.ClassroomAssignmentId)).ToArrayAsync(ct);
        var now = clock.UtcNow;
        var ranked = ClassroomExerciseRanking.Calculate(students.Select(student =>
        {
            var exercises = assignments.Select(assignment =>
            {
                var studentAttempts = attempts.Where(x => x.ClassroomAssignmentId == assignment.Id && x.StudentUserId == student.StudentUserId).OrderBy(x => x.SubmittedAtUtc).ToArray();
                var latest = studentAttempts.LastOrDefault();
                var completed = studentAttempts.Any(x => x.IsCorrect) || studentAttempts.Length >= assignment.MaximumAttempts || assignment.DueAtUtc is { } due && due <= now;
                return new ClassroomExerciseCompletionScore(completed, latest?.Score ?? 0m, completed ? latest?.SubmittedAtUtc ?? assignment.DueAtUtc : null);
            }).ToArray();
            return new ClassroomExerciseParticipantScore(student.StudentUserId, student.DisplayName, exercises);
        }));
        var results = ranked.Select(x => new ClassroomExerciseResultItemDto(x.StudentUserId, x.StudentName, x.ExerciseCount, x.Score, x.Rank, x.LastFinishedAtUtc)).ToArray();
        var publication = ClassroomExerciseResultPublication.Create(sessionId, teacherUserId, now, JsonSerializer.Serialize(results));
        db.ClassroomExerciseResultPublications.Add(publication);
        await db.SaveChangesAsync(ct);
        var dto = new ClassroomExerciseResultsDto(publication.Id, sessionId, publication.PublishedAtUtc, results);
        await realtime.PublishExerciseResultsAsync(dto, ct);
        return dto;
    }

    public async Task<ClassroomActivityRankingDto> PublishActivityRankingAsync(Guid sessionId, Guid activityId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var offering = await db.CourseOfferings.AsNoTracking().SingleAsync(x => x.Id == session.OfferingId, ct);
        var activity = await ActivityForCourseAsync(activityId, offering.CourseId, ct);
        if (activity.ActivityType != CourseActivityTypes.Test && activity.ActivityType != CourseActivityTypes.Homework)
            throw new DomainException("classroom_results.unsupported_activity", "Only evaluations and homework have an activity ranking.");

        ClassroomActivityRankingItemDto[] ranked;
        if (activity.ActivityType == CourseActivityTypes.Test)
        {
            var report = await GetEvaluationResultsAsync(sessionId, activityId, teacherUserId, ct);
            ranked = RankActivityResults(report.Students.Select(x => new ActivityRankingSource(x.StudentUserId, x.StudentName, x.AnsweredQuestions, x.TotalQuestions, x.Score, x.MaximumScore, x.FinishedAtUtc)));
        }
        else
        {
            var report = await GetHomeworkResultsAsync(sessionId, activityId, teacherUserId, ct);
            ranked = RankActivityResults(report.Students.Select(x => new ActivityRankingSource(x.StudentUserId, x.StudentName, x.ReviewedSheets, x.TotalSheets, x.Score, x.MaximumScore, x.Sheets.Where(sheet => sheet.ReviewedAtUtc.HasValue).MaxBy(sheet => sheet.ReviewedAtUtc)?.ReviewedAtUtc)));
        }

        var now = clock.UtcNow;
        var publication = ClassroomExerciseResultPublication.CreateActivity(sessionId, activityId, activity.ActivityType, teacherUserId, now, JsonSerializer.Serialize(ranked));
        db.ClassroomExerciseResultPublications.Add(publication);
        await db.SaveChangesAsync(ct);
        var dto = new ClassroomActivityRankingDto(publication.Id, sessionId, activityId, activity.Name, activity.ActivityType, now, ranked);
        await realtime.PublishActivityRankingAsync(dto, ct);
        return dto;
    }

    private static ClassroomActivityRankingItemDto[] RankActivityResults(IEnumerable<ActivityRankingSource> rows) => rows
        .OrderByDescending(x => x.Score)
        .ThenByDescending(x => x.CompletedCount)
        .ThenBy(x => x.LastCompletedAtUtc ?? DateTimeOffset.MaxValue)
        .ThenBy(x => x.StudentName, StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("es-ES"), false))
        .Select((x, index) => new ClassroomActivityRankingItemDto(x.StudentUserId, x.StudentName, x.CompletedCount, x.TotalCount, x.Score, x.MaximumScore, index + 1, x.LastCompletedAtUtc))
        .ToArray();

    private sealed record ActivityRankingSource(Guid StudentUserId, string StudentName, int CompletedCount, int TotalCount, decimal Score, decimal MaximumScore, DateTimeOffset? LastCompletedAtUtc);

    public async Task<IReadOnlyCollection<TeacherPuzzleTopicDto>> ListAvailablePuzzleTopicsAsync(Guid sessionId, string difficulty, Guid teacherUserId, CancellationToken ct)
    {
        _ = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var parsedDifficulty = ParsePuzzleDifficulty(difficulty);
        return await (from topic in db.PuzzleTopics.AsNoTracking()
                      join puzzle in db.Puzzles.AsNoTracking() on topic.Id equals puzzle.TopicId
                      where topic.Status == Chess.Domain.Backoffice.PublicationStatus.Active
                            && puzzle.Status == Chess.Domain.Backoffice.PublicationStatus.Active
                            && puzzle.Difficulty == parsedDifficulty
                      group puzzle by new { topic.Id, topic.Name, topic.SortOrder } into available
                      orderby available.Key.SortOrder, available.Key.Name
                      select new TeacherPuzzleTopicDto(available.Key.Id, available.Key.Name, available.Count()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyCollection<TeacherPuzzleDto>> ListAvailablePuzzlesAsync(Guid sessionId, Guid topicId, string difficulty, Guid teacherUserId, CancellationToken ct)
    {
        _ = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (topicId == Guid.Empty) throw new DomainException("assignment.topic_required", "A puzzle topic is required.");
        var parsedDifficulty = ParsePuzzleDifficulty(difficulty);
        var exercises = await (from puzzle in db.Puzzles.AsNoTracking()
                               join topic in db.PuzzleTopics.AsNoTracking() on puzzle.TopicId equals topic.Id
                               where puzzle.TopicId == topicId
                                     && topic.Status == Chess.Domain.Backoffice.PublicationStatus.Active
                                     && puzzle.Status == Chess.Domain.Backoffice.PublicationStatus.Active
                                     && puzzle.Difficulty == parsedDifficulty
                               select new TeacherPuzzleDto(puzzle.Id, puzzle.Code, puzzle.Name, topic.Id, topic.Name, puzzle.Difficulty.ToString()))
            .ToListAsync(ct);
        var spanishNumericOrder = Comparer<string>.Create((left, right) => System.Globalization.CultureInfo.GetCultureInfo("es-ES").CompareInfo.Compare(
            left,
            right,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.NumericOrdering));
        return exercises.OrderBy(exercise => exercise.Code, spanishNumericOrder).ToArray();
    }

    private static Chess.Domain.Training.BattleRushDifficulty ParsePuzzleDifficulty(string difficulty)
        => Enum.TryParse<Chess.Domain.Training.BattleRushDifficulty>((difficulty ?? string.Empty).Trim(), true, out var parsed) && Enum.IsDefined(parsed)
            ? parsed
            : throw new DomainException("assignment.difficulty_invalid", "Puzzle difficulty must be Easy, Normal, or Hard.");

    public async Task<ClassroomAssignmentDto> CreateAssignmentAsync(Guid sessionId, CreateClassroomAssignmentRequest request, Guid teacherUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status != ClassroomStatus.Open)
            throw new DomainException("assignment.classroom_not_open", "The classroom must be open before assigning an exercise.");
        var puzzle = await db.Puzzles.SingleOrDefaultAsync(x => x.Id == request.PuzzleId && x.Status == Chess.Domain.Backoffice.PublicationStatus.Active, ct)
            ?? throw new DomainException("assignment.puzzle_not_found", "Puzzle was not found or is inactive.");
        if (request.DurationMinutes is < 1 or > 1440)
            throw new DomainException("assignment.duration_invalid", "The exercise duration must be between 1 and 1440 minutes.");
        var existing = await db.ClassroomAssignments.SingleOrDefaultAsync(x => x.ClassroomSessionId == sessionId && x.PuzzleId == request.PuzzleId, ct);
        if (existing is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return AssignmentDto(existing, puzzle.Code, puzzle.Name, await RubricForAssignmentAsync(existing.Id, ct));
        }

        var startsAtUtc = clock.UtcNow.AddSeconds(2);
        var assignment = ClassroomAssignment.Create(sessionId, puzzle.Id, null, request.MaximumAttempts, request.CorrectScore, request.IncorrectScore, request.Instructions, puzzle.Code, puzzle.Name, puzzle.Hint, puzzle.InitialMove, puzzle.FinalMove, puzzle.SolutionMoves, puzzle.Fen, puzzle.Pgn, session.CurrentFen, session.CurrentPgn, session.PgnSelectedPath, session.BoardRevision, durationMinutes: request.DurationMinutes, startsAtUtc: startsAtUtc);
        db.ClassroomAssignments.Add(assignment);
        var criteria = BuildRubricCriteria(assignment, request.RubricCriteria);
        db.ClassroomAssignmentRubricCriteria.AddRange(criteria);
        var students = await db.Enrollments.AsNoTracking().Where(x => x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active).Select(x => new { x.Id, x.StudentUserId }).ToListAsync(ct);
        var notifications = students.Select(student => UserNotification.Create(student.StudentUserId, "classroom.assignment", "Nuevo ejercicio asignado", $"Tienes el ejercicio {puzzle.Name} disponible en tu aula.", $"/academias/aula/{student.Id}", clock.UtcNow)).ToArray();
        db.UserNotifications.AddRange(notifications);
        db.NotificationOutboxMessages.AddRange(notifications.Select(notification => NotificationOutboxMessage.Create(notification, clock.UtcNow)));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsDuplicateAssignment(exception))
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomAssignments.AsNoTracking().SingleAsync(x => x.ClassroomSessionId == sessionId && x.PuzzleId == request.PuzzleId, ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return AssignmentDto(durable, puzzle.Code, puzzle.Name, await RubricForAssignmentAsync(durable.Id, ct));
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        await realtime.PublishAssignmentCreatedAsync(new ClassroomAssignmentCreatedDto(session.Id, assignment.Id, clock.UtcNow, assignment.StartsAtUtc, assignment.DueAtUtc, assignment.DurationMinutes), ct);
        return AssignmentDto(assignment, puzzle.Code, puzzle.Name, CriteriaFor(criteria, assignment.Id));
    }

    public async Task<ClassroomAssignmentDto> CreatePgnAssignmentAsync(Guid sessionId, CreateClassroomPgnAssignmentRequest request, Guid teacherUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        if (session.Status != ClassroomStatus.Open)
            throw new DomainException("assignment.classroom_not_open", "The classroom must be open before assigning an exercise.");
        if (request.DurationMinutes is < 1 or > 1440)
            throw new DomainException("assignment.duration_invalid", "The exercise duration must be between 1 and 1440 minutes.");
        var source = (request.Source ?? string.Empty).Trim().ToLowerInvariant();
        if (source is not ("last" or "file"))
            throw new DomainException("assignment.source_invalid", "The PGN exercise source must be last or file.");
        var parsed = rulesEngine.LoadPgn(request.Pgn);
        var coordinateMoves = parsed.MainlineCoordinateMoves?.ToArray() ?? [];
        if (coordinateMoves.Length == 0)
            throw new DomainException("assignment.recorded_pgn_invalid", "The PGN exercise must contain at least one legal move.");
        var suffix = Guid.NewGuid().ToString("N", System.Globalization.CultureInfo.InvariantCulture)[..6];
        var code = $"ej-classroom-{clock.UtcNow:yyyyMMdd-HHmmss}-{suffix}";
        var displayName = source == "file" && !string.IsNullOrWhiteSpace(request.FileName)
            ? $"Ejercicio - {Path.GetFileNameWithoutExtension(request.FileName).Trim()}"
            : $"Ejercicio - {code}";
        if (displayName.Length > 200) displayName = displayName[..200];
        var startsAtUtc = clock.UtcNow.AddSeconds(2);
        var assignment = ClassroomAssignment.CreateFromPgn(session.Id, source, code, displayName, parsed.InitialFen, parsed.Pgn, string.Join(' ', coordinateMoves), null, request.MaximumAttempts, request.CorrectScore, request.IncorrectScore, request.Instructions, session.CurrentFen, session.CurrentPgn, session.PgnSelectedPath, session.BoardRevision, request.DurationMinutes, startsAtUtc);
        db.ClassroomAssignments.Add(assignment);
        var criteria = BuildRubricCriteria(assignment, request.RubricCriteria);
        db.ClassroomAssignmentRubricCriteria.AddRange(criteria);
        var students = await db.Enrollments.AsNoTracking().Where(x => x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active).Select(x => new { x.Id, x.StudentUserId }).ToListAsync(ct);
        var notifications = students.Select(student => UserNotification.Create(student.StudentUserId, "classroom.assignment", "Nuevo ejercicio asignado", $"Tienes el ejercicio {displayName} disponible en tu aula.", $"/academias/aula/{student.Id}", clock.UtcNow)).ToArray();
        db.UserNotifications.AddRange(notifications);
        db.NotificationOutboxMessages.AddRange(notifications.Select(notification => NotificationOutboxMessage.Create(notification, clock.UtcNow)));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        await realtime.PublishAssignmentCreatedAsync(new ClassroomAssignmentCreatedDto(session.Id, assignment.Id, clock.UtcNow, assignment.StartsAtUtc, assignment.DueAtUtc, assignment.DurationMinutes), ct);
        return AssignmentDto(assignment, string.Empty, string.Empty, CriteriaFor(criteria, assignment.Id));
    }

    public async Task<ClassroomAssignmentAttemptResultDto> UpdateAssignmentAttemptFeedbackAsync(Guid sessionId, Guid assignmentId, Guid attemptId, UpdateClassroomAssignmentAttemptFeedbackRequest request, Guid teacherUserId, CancellationToken ct)
    {
        _ = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        var assignment = await db.ClassroomAssignments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assignmentId && x.ClassroomSessionId == sessionId, ct)
            ?? throw new DomainException("assignment.not_found", "Assignment was not found.");
        var attempt = await db.ClassroomAssignmentAttempts.SingleOrDefaultAsync(x => x.Id == attemptId && x.ClassroomAssignmentId == assignmentId, ct)
            ?? throw new DomainException("assignment_attempt.not_found", "Assignment attempt was not found.");
        var feedbackChanged = !string.Equals(attempt.TeacherFeedback, (request.Feedback ?? string.Empty).Trim(), StringComparison.Ordinal);
        if (feedbackChanged) attempt.UpdateTeacherFeedback(request.Feedback, teacherUserId, clock.UtcNow);
        var criteria = await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var rubricChanged = false;
        if (request.RubricScores is not null)
        {
            var requested = request.RubricScores.ToArray();
            if (criteria.Count == 0 || requested.Length != criteria.Count || requested.Select(x => x.CriterionId).Distinct().Count() != requested.Length || requested.Any(x => criteria.All(criterion => criterion.Id != x.CriterionId))) throw new DomainException("assignment_rubric_score.invalid_criteria", "Every assignment rubric criterion must be assessed exactly once.");
            var existing = await db.ClassroomAssignmentAttemptRubricScores.Where(x => x.ClassroomAssignmentAttemptId == attemptId).ToDictionaryAsync(x => x.ClassroomAssignmentRubricCriterionId, ct);
            foreach (var criterion in criteria)
            {
                var score = requested.Single(x => x.CriterionId == criterion.Id);
                if (score.Score > criterion.MaximumScore) throw new DomainException("assignment_rubric_score.exceeds_maximum", "The rubric score exceeds its maximum.");
                if (existing.TryGetValue(criterion.Id, out var assessment))
                {
                    if (assessment.Score != score.Score || !string.Equals(assessment.Feedback, (score.Feedback ?? string.Empty).Trim(), StringComparison.Ordinal)) { assessment.Update(score.Score, score.Feedback, teacherUserId, clock.UtcNow); rubricChanged = true; }
                }
                else { db.ClassroomAssignmentAttemptRubricScores.Add(ClassroomAssignmentAttemptRubricScore.Create(attempt.Id, criterion.Id, score.Score, score.Feedback, teacherUserId, clock.UtcNow)); rubricChanged = true; }
            }
            if (rubricChanged && attempt.Score != requested.Sum(x => x.Score)) attempt.UpdateScore(requested.Sum(x => x.Score));
        }
        if (feedbackChanged || rubricChanged)
        {
            if (!feedbackChanged) attempt.RecordReview(teacherUserId, clock.UtcNow);
            var notification = UserNotification.Create(attempt.StudentUserId, "classroom.review", "Tu ejercicio fue revisado", "El docente registró retroalimentación o una calificación para tu intento.", "/academias", clock.UtcNow);
            db.UserNotifications.Add(notification); db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, clock.UtcNow));
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { throw new DomainException("assignment_review.conflict", "The assignment review changed while it was being saved."); }
        }
        var student = await db.Users.AsNoTracking().SingleAsync(x => x.Id == attempt.StudentUserId, ct);
        var scores = await db.ClassroomAssignmentAttemptRubricScores.AsNoTracking().Where(x => x.ClassroomAssignmentAttemptId == attempt.Id).ToListAsync(ct);
        return AttemptResultDto(attempt, assignment, student.DisplayName, student.Email, criteria, scores);
    }

    private async Task<ClassroomSession> SessionForTeacherAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        await teachingAccess.EnsureCanTeachSessionAsync(sessionId, teacherUserId, ct);
        return await db.ClassroomSessions.SingleAsync(x => x.Id == sessionId, ct);
    }

    private async Task<Guid> CourseIdForTeacherSessionAsync(Guid sessionId, Guid teacherUserId, CancellationToken ct)
    {
        var session = await SessionForTeacherAsync(sessionId, teacherUserId, ct);
        return await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.CourseId).SingleAsync(ct);
    }

    private Task<bool> CategoryBelongsToCourseAsync(Guid categoryId, Guid courseId, CancellationToken ct) =>
        (from category in db.CourseCategories.AsNoTracking() join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id where category.Id == categoryId && module.CourseId == courseId select category.Id).AnyAsync(ct);

    private async Task<CourseActivity> ActivityForCourseAsync(Guid activityId, Guid courseId, CancellationToken ct) =>
        await (from activity in db.CourseActivities join category in db.CourseCategories on activity.CategoryId equals category.Id join module in db.CourseModules on category.ModuleId equals module.Id where activity.Id == activityId && module.CourseId == courseId select activity).SingleOrDefaultAsync(ct) ?? throw new DomainException("course_activity.not_found", "Activity was not found.");

    private async Task<CourseSheet> SheetForCourseAsync(Guid sheetId, Guid courseId, CancellationToken ct) =>
        await (from sheet in db.CourseSheets join activity in db.CourseActivities on sheet.ActivityId equals activity.Id join category in db.CourseCategories on activity.CategoryId equals category.Id join module in db.CourseModules on category.ModuleId equals module.Id where sheet.Id == sheetId && module.CourseId == courseId select sheet).SingleOrDefaultAsync(ct) ?? throw new DomainException("course_sheet.not_found", "Sheet was not found.");

    private async Task RemoveContentDependentsAsync(Guid[] activityIds, Guid[] sheetIds, CancellationToken ct)
    {
        if (activityIds.Length > 0)
        {
            var publications = await db.ClassroomExerciseResultPublications.Where(x => x.CourseActivityId.HasValue && activityIds.Contains(x.CourseActivityId.Value)).ToListAsync(ct);
            db.ClassroomExerciseResultPublications.RemoveRange(publications);
        }
        if (sheetIds.Length == 0) return;
        var progress = await db.LearningContentProgresses.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var results = await db.CourseSheetResults.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var resultIds = results.Select(x => x.Id).ToArray();
        var responses = await db.CourseSheetResponses.Where(x => resultIds.Contains(x.CourseSheetResultId)).ToListAsync(ct);
        var options = await db.CourseSheetOptions.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        db.LearningContentProgresses.RemoveRange(progress);
        db.CourseSheetResponses.RemoveRange(responses);
        db.CourseSheetResults.RemoveRange(results);
        db.CourseSheetOptions.RemoveRange(options);
    }

    private Task TemporarilyClearModuleOrderAsync(Guid courseId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseModules.Where(x => x.CourseId == courseId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;

    private async Task PersistModuleOrderAsync(Guid courseId, List<CourseModule> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearModuleOrderAsync(courseId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].Update(ordered[index].Name, index + 1, ordered[index].Description);
            db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    private Task TemporarilyClearCategoryOrderAsync(Guid moduleId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseCategories.Where(x => x.ModuleId == moduleId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;

    private async Task PersistCategoryOrderAsync(Guid moduleId, List<CourseCategory> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearCategoryOrderAsync(moduleId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].Update(ordered[index].Name, ordered[index].Description, index + 1);
            db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    private Task TemporarilyClearActivityOrderAsync(Guid categoryId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseActivities.Where(x => x.CategoryId == categoryId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;

    private async Task PersistActivityOrderAsync(Guid categoryId, List<CourseActivity> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearActivityOrderAsync(categoryId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            var item = ordered[index];
            item.Update(item.Name, item.Description, item.ActivityType, item.EstimatedMinutes, item.MaximumQuestions, index + 1);
            db.Entry(item).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    private Task TemporarilyClearSheetOrderAsync(Guid activityId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseSheets.Where(x => x.ActivityId == activityId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;

    private async Task PersistSheetOrderAsync(Guid activityId, List<CourseSheet> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearSheetOrderAsync(activityId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].SetSortOrder(index + 1);
            db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    private Task TemporarilyClearOptionOrderAsync(Guid sheetId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;

    private async Task PersistOptionOrderAsync(Guid sheetId, List<CourseSheetOption> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearOptionOrderAsync(sheetId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].SetSortOrder(index + 1);
            db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    private async Task<IReadOnlyCollection<CourseContentModuleDto>> CourseContentAsync(Guid courseId, CancellationToken ct)
    {
        var modules = await db.CourseModules.AsNoTracking().Where(x => x.CourseId == courseId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var moduleIds = modules.Select(x => x.Id).ToArray();
        var categories = await db.CourseCategories.AsNoTracking().Where(x => moduleIds.Contains(x.ModuleId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var categoryIds = categories.Select(x => x.Id).ToArray();
        var activities = await db.CourseActivities.AsNoTracking().Where(x => categoryIds.Contains(x.CategoryId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToArray();
        var sheets = await db.CourseSheets.AsNoTracking().Where(x => activityIds.Contains(x.ActivityId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray();
        var options = await db.CourseSheetOptions.AsNoTracking().Where(x => sheetIds.Contains(x.CourseSheetId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        return modules.Select(module => new CourseContentModuleDto(
            module.Id, module.Name, module.SortOrder, module.IsVisible,
            categories.Where(category => category.ModuleId == module.Id).Select(category => new CourseCategoryDto(
                category.Id, category.Name, category.Description, category.SortOrder, category.IsVisible,
                activities.Where(activity => activity.CategoryId == category.Id).Select(activity => new CourseActivityDto(
                    activity.Id, activity.Name, activity.Description, activity.ActivityType, activity.EstimatedMinutes, activity.MaximumQuestions, activity.SortOrder, activity.IsVisible,
                    sheets.Where(sheet => sheet.ActivityId == activity.Id).Select(sheet => new CourseSheetDto(
                        sheet.Id, sheet.Name, sheet.Description, sheet.Text1, sheet.Score, sheet.SortOrder, false, CourseSheetQuestionTypes.Code(sheet.QuestionType), activity.EstimatedMinutes,
                        options.Where(option => option.CourseSheetId == sheet.Id).Select(option => new CourseSheetOptionDto(option.Id, option.Name, option.Description, option.IsCorrect, option.SortOrder)).ToArray(),
                        sheet.AttachmentPath is not null && sheet.AttachmentFileName is not null && sheet.AttachmentContentType is not null && sheet.AttachmentSize is { } size
                            ? new CourseMaterialAttachmentDto(sheet.AttachmentFileName, sheet.AttachmentContentType, size)
                            : null)).ToArray())).ToArray())).ToArray(), module.Description)).ToArray();
    }

    private async Task PublishCourseVisibilityAsync(Guid courseId, Guid activityId, bool isVisible, CancellationToken ct)
    {
        var changedAt = clock.UtcNow;
        var sessionIds = await (from classroom in db.ClassroomSessions.AsNoTracking()
                                join offering in db.CourseOfferings.AsNoTracking() on classroom.OfferingId equals offering.Id
                                where offering.CourseId == courseId && classroom.Status == ClassroomStatus.Open
                                select classroom.Id).ToArrayAsync(ct);
        foreach (var classroomSessionId in sessionIds)
            await realtime.PublishCourseActivityVisibilityUpdatedAsync(new CourseActivityVisibilityChangedDto(classroomSessionId, courseId, activityId, isVisible, changedAt), ct);
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await action(); }
            catch (Exception exception) when (db.Database.IsSqlServer() && attempt < maximumAttempts && IsSqlDeadlock(exception))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }
    }

    private static bool IsSqlDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 }) return true;
        }
        return false;
    }

    private static bool IsAttendanceAlreadyJoined(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_ClassroomAttendances_ClassroomSessionId_StudentUserId", StringComparison.OrdinalIgnoreCase) == true;
    private static bool IsDuplicateAssignment(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_ClassroomAssignments_ClassroomSessionId_PuzzleId", StringComparison.OrdinalIgnoreCase) == true;
    private static bool IsDuplicateMessageCommand(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_ClassroomMessages_ClassroomSessionId_SenderUserId_CommandId", StringComparison.OrdinalIgnoreCase) == true;

    private async Task<IReadOnlyCollection<ClassroomAssignmentRubricCriterionDto>> RubricForAssignmentAsync(Guid assignmentId, CancellationToken ct) => CriteriaFor(await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).ToListAsync(ct), assignmentId);
    private static ClassroomAssignmentRubricCriterionDto[] CriteriaFor(IEnumerable<ClassroomAssignmentRubricCriterion> criteria, Guid assignmentId) => criteria.Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).Select(x => new ClassroomAssignmentRubricCriterionDto(x.Id, x.Name, x.Description, x.MaximumScore, x.SortOrder)).ToArray();
    private static ClassroomAssignmentDto AssignmentDto(ClassroomAssignment assignment, string puzzleCode, string puzzleName, IReadOnlyCollection<ClassroomAssignmentRubricCriterionDto> criteria) => new(assignment.Id, assignment.ClassroomSessionId, assignment.PuzzleId, SnapshotOrCurrent(assignment.PuzzleCodeSnapshot, puzzleCode), SnapshotOrCurrent(assignment.PuzzleNameSnapshot, puzzleName), assignment.DueAtUtc, assignment.MaximumAttempts, assignment.CorrectScore, assignment.IncorrectScore, assignment.Instructions, criteria, assignment.Source, assignment.PuzzleFenSnapshot, assignment.PuzzlePgnSnapshot, assignment.BoardFenSnapshot, assignment.BoardPgnSnapshot, assignment.BoardPgnSelectedPathSnapshot, assignment.BoardRevisionSnapshot, assignment.StartsAtUtc, assignment.DurationMinutes);
    private static string SnapshotOrCurrent(string snapshot, string current) => string.IsNullOrWhiteSpace(snapshot) ? current : snapshot;
    private static UserNotificationDto ToNotificationDto(UserNotification notification) => new(notification.Id, notification.Type, notification.Title, notification.Body, notification.PublicTargetPath, notification.CreatedAtUtc, notification.ReadAtUtc);
    private static ClassroomAssignmentRubricCriterion[] BuildRubricCriteria(ClassroomAssignment assignment, IReadOnlyCollection<ClassroomAssignmentRubricCriterionRequest>? requestCriteria)
    {
        var requested = requestCriteria?.ToArray() ?? [];
        if (requested.Length == 0) return [];
        if (requested.Length > 10) throw new DomainException("assignment_rubric.too_many_criteria", "An assignment can have at most 10 rubric criteria.");
        var criteria = requested.Select((item, index) => ClassroomAssignmentRubricCriterion.Create(assignment.Id, item.Name, item.Description, item.MaximumScore, index + 1)).ToArray();
        if (criteria.Sum(x => x.MaximumScore) != assignment.CorrectScore) throw new DomainException("assignment_rubric.score_mismatch", "The rubric total must match the correct-answer score.");
        return criteria;
    }
    private ClassroomAssignmentAttemptResultDto AttemptResultDto(ClassroomAssignmentAttempt attempt, ClassroomAssignment assignment, string studentName, string studentEmail, IReadOnlyCollection<ClassroomAssignmentRubricCriterion> criteria, IReadOnlyCollection<ClassroomAssignmentAttemptRubricScore> scores)
    {
        var rubric = criteria.Select(criterion => { var score = scores.SingleOrDefault(x => x.ClassroomAssignmentAttemptId == attempt.Id && x.ClassroomAssignmentRubricCriterionId == criterion.Id); return new ClassroomAssignmentAttemptRubricScoreDto(criterion.Id, criterion.Name, criterion.Description, criterion.MaximumScore, score?.Score ?? 0m, score?.Feedback ?? string.Empty, score?.UpdatedAtUtc); }).ToArray();
        var initialFen = assignment.PuzzleFenSnapshot;
        var attemptPgn = BuildAttemptPgn(initialFen, attempt.Answer);
        return new ClassroomAssignmentAttemptResultDto(attempt.Id, attempt.ClassroomAssignmentId, studentName, studentEmail, attempt.AttemptNumber, attempt.Answer, attempt.IsCorrect, attempt.Score, attempt.TeacherFeedback, attempt.FeedbackUpdatedAtUtc, attempt.SubmittedAtUtc, rubric, initialFen, attemptPgn, assignment.PuzzlePgnSnapshot, assignment.BoardFenSnapshot, assignment.BoardPgnSnapshot, assignment.BoardPgnSelectedPathSnapshot);
    }

    private string BuildAttemptPgn(string initialFen, string answer)
    {
        if (string.IsNullOrWhiteSpace(initialFen) || string.IsNullOrWhiteSpace(answer)) return string.Empty;
        var fen = initialFen;
        var fenParts = initialFen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var whiteToMove = fenParts.ElementAtOrDefault(1) != "b";
        var moveNumber = int.TryParse(fenParts.ElementAtOrDefault(5), out var parsedMoveNumber) ? parsedMoveNumber : 1;
        var sans = new List<string>();
        foreach (var move in SplitCoordinateMoves(answer))
        {
            var applied = rulesEngine.ApplyMove(fen, move[..2], move.Substring(2, 2), move.Length == 5 ? move[4].ToString() : null);
            if (whiteToMove) sans.Add($"{moveNumber}. {applied.San}");
            else
            {
                sans.Add(sans.Count == 0 ? $"{moveNumber}... {applied.San}" : applied.San);
                moveNumber++;
            }
            whiteToMove = !whiteToMove;
            fen = applied.FenAfter;
        }
        return $"[SetUp \"1\"]\n[FEN \"{initialFen}\"]\n\n{string.Join(' ', sans)} *";
    }

    private static List<string> SplitCoordinateMoves(string value)
    {
        var normalized = string.Concat((value ?? string.Empty).ToLowerInvariant().Where(char.IsLetterOrDigit));
        var moves = new List<string>();
        for (var index = 0; index < normalized.Length;)
        {
            if (normalized.Length - index < 4) throw new DomainException("assignment_attempt.invalid_sequence", "The assignment attempt sequence is invalid.");
            var length = normalized.Length - index > 4 && "qrbn".Contains(normalized[index + 4]) ? 5 : 4;
            moves.Add(normalized.Substring(index, length));
            index += length;
        }
        return moves;
    }

    private IQueryable<ClassroomMessageDto> MessageQuery(Guid sessionId, Guid? messageId = null) => from message in db.ClassroomMessages.AsNoTracking()
                                                               join sender in db.Users.AsNoTracking() on message.SenderUserId equals sender.Id
        where message.ClassroomSessionId == sessionId && message.SentAtUtc >= messageModeration.RetainedSince(clock.UtcNow) && (!messageId.HasValue || message.Id == messageId.Value)
                                                               orderby message.SentAtUtc ascending, message.Id
                                                               select new ClassroomMessageDto(message.Id, message.ClassroomSessionId, message.SenderUserId, sender.DisplayName, message.Body, message.SentAtUtc, message.AttachmentKey, message.AttachmentFileName, message.AttachmentContentType);

    private sealed record TeacherClassroomSessionRow(ClassroomSession Session, string AcademyName, string CourseName, string OfferingName);
    private sealed record TeacherCourseGroupRow(Guid OfferingId, Guid AcademyId, string AcademyName, Guid CourseId, string CourseCode, string CourseName, string OfferingName, string OfferingDescription, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, string Schedule, OfferingStatus Status, int SessionCount, OfferingClassroomMode ClassroomMode, DateTimeOffset? ClassroomAvailableFromUtc);
    private ClassroomTransmissionStatusChangedDto TransmissionChange(ClassroomSession session) => new(session.Id, session.IsTransmissionActive, session.IsTransmissionActive ? session.PublicMeetingUrl(jitsi.Value.Domain) ?? string.Empty : string.Empty, clock.UtcNow, session.TransmissionStartedAtUtc, session.TransmissionEndedAtUtc);
    private TeacherClassroomSessionDto Map(TeacherClassroomSessionRow row) => new(row.Session.Id, row.AcademyName, row.CourseName, row.OfferingName, row.Session.StartsAtUtc, row.Session.EndsAtUtc, row.Session.Status.ToString(), row.Session.PublicMeetingUrl(jitsi.Value.Domain) ?? string.Empty, row.Session.IsTransmissionActive, row.Session.TransmissionStartedAtUtc, row.Session.TransmissionEndedAtUtc);

    private IQueryable<TeacherClassroomSessionRow> Query(Guid teacher, Guid? sessionId = null)
    {
        var sessions = db.ClassroomSessions.AsNoTracking().Where(session =>
            session.TeacherUserId == teacher && db.CourseOfferings.Any(offering => offering.Id == session.OfferingId && offering.TeacherUserId == teacher));
        if (sessionId is Guid id) sessions = sessions.Where(session => session.Id == id);
        return from session in sessions
        join offering in db.CourseOfferings.AsNoTracking() on session.OfferingId equals offering.Id
        join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
        join academy in db.Academies.AsNoTracking() on offering.AcademyId equals academy.Id
        orderby session.StartsAtUtc descending
        select new TeacherClassroomSessionRow(session, academy.Name, course.Name, offering.Name);
    }
}
