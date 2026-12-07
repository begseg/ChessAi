using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Chess.Application.Games;
using Chess.Infrastructure.Integrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System.Data;
using System.Text.Json;

namespace Chess.Infrastructure.Persistence;

internal sealed class StudentLearningService(ChessDbContext db, IClock clock, IChessRulesEngine rulesEngine, IFieldProtector fieldProtector, IClassroomRealtimePublisher realtime, IOptions<JitsiOptions> jitsi, ClassroomMessageModerationPolicy messageModeration, IMercadoPagoGateway mercadoPago) : IStudentLearningService
{
    public async Task<ClassroomBoardDto> GetMyClassroomBoardAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        var session = await SessionForStudentAsync(classroomSessionId, studentUserId, false, ct);
        if (session.Status is not (ClassroomStatus.Open or ClassroomStatus.Closed)) throw new DomainException("learning.classroom_not_found", "The classroom session was not found.");
        return await BoardDtoAsync(session, ct);
    }

    public async Task<ClassroomBoardDto> MakeMyClassroomBoardMoveAsync(Guid classroomSessionId, MakeClassroomBoardMoveRequest request, Guid studentUserId, CancellationToken ct)
    {
        var session = await SessionForStudentAsync(classroomSessionId, studentUserId, true, ct);
        var isPresent = await db.ClassroomAttendances.AsNoTracking().AnyAsync(x => x.ClassroomSessionId == session.Id && x.StudentUserId == studentUserId && x.JoinedAtUtc != null && x.LeftAtUtc == null, ct);
        if (!isPresent) throw new DomainException("classroom.board_controller_not_present", "Debes estar presente en el aula para mover las piezas asignadas.");
        session.EnsureCanMoveBoard(studentUserId);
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

    public async Task<ClassroomBoardAnnotationsDto> GetMyClassroomBoardAnnotationsAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        var session = await SessionForStudentAsync(classroomSessionId, studentUserId, false, ct);
        if (session.Status is not (ClassroomStatus.Open or ClassroomStatus.Closed)) throw new DomainException("learning.classroom_not_found", "The classroom session was not found.");
        var annotations = await db.ClassroomBoardAnnotations.AsNoTracking().Where(x => x.ClassroomSessionId == session.Id).OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).Select(x => new ClassroomBoardAnnotationDto(x.Id, x.Kind.ToString(), x.FromSquare, x.ToSquare, x.Color, x.AuthorUserId, x.CreatedAtUtc)).ToArrayAsync(ct);
        return new ClassroomBoardAnnotationsDto(session.Id, session.AnnotationRevision, annotations);
    }

    public Task<ClassroomAttendanceDto> JoinClassroomAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => JoinClassroomCoreAsync(classroomSessionId, studentUserId, ct), ct);

    private async Task<ClassroomAttendanceDto> JoinClassroomCoreAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await db.ClassroomSessions.SingleOrDefaultAsync(x => x.Id == classroomSessionId && x.Status != ClassroomStatus.Cancelled, ct)
            ?? throw new DomainException("learning.classroom_not_found", "The classroom session was not found.");
        if (session.Status == ClassroomStatus.Closed)
            throw new DomainException("learning.classroom_closed", "La sesión ya finalizó.");
        if (session.Status != ClassroomStatus.Open)
            throw new DomainException("attendance.classroom_not_open", "El docente aún no ha iniciado la sesión.");
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.StudentUserId == studentUserId && x.OfferingId == session.OfferingId, ct);
        if (enrollment is null)
            throw new DomainException("learning.classroom_not_found", "The classroom session was not found.");
        if (enrollment.Status != EnrollmentStatus.Active)
            throw new DomainException("learning.enrollment_not_active", "No cuenta con una matrícula aprobada para este grupo. Por favor, comuníquese con soporte.");
        var existing = await db.ClassroomAttendances.SingleOrDefaultAsync(x => x.ClassroomSessionId == classroomSessionId && x.StudentUserId == studentUserId, ct);
        if (existing is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return ClassroomAttendanceDtoMapper.Map(existing, session.StartsAtUtc, string.Empty, string.Empty);
        }
        var isFreeCourse = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == session.OfferingId).Select(x => x.Amount == 0m).SingleAsync(ct);
        if (!isFreeCourse && enrollment.AvailableSessions < 1)
            throw new DomainException("enrollment.no_available_sessions", "No cuenta con sesiones disponibles para este grupo. Por favor, comuníquese con soporte.");
        if (!isFreeCourse) enrollment.ConsumeSession();
        var attendance = ClassroomAttendance.Join(classroomSessionId, studentUserId, clock.UtcNow);
        db.ClassroomAttendances.Add(attendance);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsAttendanceAlreadyJoined(exception))
        {
            db.ChangeTracker.Clear();
            var persisted = await db.ClassroomAttendances.AsNoTracking().SingleOrDefaultAsync(x => x.ClassroomSessionId == classroomSessionId && x.StudentUserId == studentUserId, ct);
            if (persisted is null) throw;
            if (transaction is not null) await transaction.CommitAsync(ct);
            return ClassroomAttendanceDtoMapper.Map(persisted, session.StartsAtUtc, string.Empty, string.Empty);
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return ClassroomAttendanceDtoMapper.Map(attendance, session.StartsAtUtc, string.Empty, string.Empty, true);
    }

    public async Task<ClassroomAttendanceDto> LeaveClassroomAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        var session = await SessionForStudentAsync(classroomSessionId, studentUserId, false, ct);
        var attendance = await db.ClassroomAttendances.SingleOrDefaultAsync(x => x.ClassroomSessionId == classroomSessionId && x.StudentUserId == studentUserId, ct)
            ?? throw new DomainException("learning.attendance_not_found", "The classroom attendance was not found.");
        var leftAtUtc = clock.UtcNow;
        attendance.ClearModeration(leftAtUtc);
        attendance.Leave(leftAtUtc);
        await db.SaveChangesAsync(ct);
        return ClassroomAttendanceDtoMapper.Map(attendance, session.StartsAtUtc, string.Empty, string.Empty);
    }

    public async Task<IReadOnlyCollection<ClassroomMessageDto>> ListClassroomMessagesAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        _ = await SessionForStudentAsync(classroomSessionId, studentUserId, false, ct);
        return await MessageQuery(classroomSessionId).ToListAsync(ct);
    }

    public async Task<ClassroomMessageDto> SendClassroomMessageAsync(Guid classroomSessionId, SendClassroomMessageRequest request, Guid studentUserId, CancellationToken ct)
    {
        (Guid ClassroomSessionId, Guid MessageId, bool Created) persisted;
        try
        {
            persisted = await RetrySqlDeadlockAsync(() => SendClassroomMessageCoreAsync(classroomSessionId, request, studentUserId, ct), ct);
        }
        catch (DbUpdateException exception) when (request.CommandId.HasValue && IsDuplicateMessageCommand(exception))
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomMessages.AsNoTracking().SingleOrDefaultAsync(message => message.ClassroomSessionId == classroomSessionId && message.SenderUserId == studentUserId && message.CommandId == request.CommandId, ct);
            if (durable is null) throw;
            persisted = (durable.ClassroomSessionId, durable.Id, false);
        }
        var result = await MessageQuery(persisted.ClassroomSessionId, persisted.MessageId).SingleAsync(ct);
        if (persisted.Created) await realtime.PublishMessageAsync(result, ct);
        return result;
    }

    private async Task<(Guid ClassroomSessionId, Guid MessageId, bool Created)> SendClassroomMessageCoreAsync(Guid classroomSessionId, SendClassroomMessageRequest request, Guid studentUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await SessionForStudentAsync(classroomSessionId, studentUserId, true, ct);
        messageModeration.EnsureAllowed(request.Body);
        if (request.CommandId is Guid commandId)
        {
            var existing = await db.ClassroomMessages.AsNoTracking().SingleOrDefaultAsync(message => message.ClassroomSessionId == session.Id && message.SenderUserId == studentUserId && message.CommandId == commandId, ct);
            if (existing is not null)
            {
                if (transaction is not null) await transaction.CommitAsync(ct);
                return (existing.ClassroomSessionId, existing.Id, false);
            }
        }
        var message = ClassroomMessage.Create(session.Id, studentUserId, request.Body, clock.UtcNow, request.CommandId, request.AttachmentKey, request.AttachmentFileName, request.AttachmentContentType);
        db.ClassroomMessages.Add(message);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return (session.Id, message.Id, true);
    }

    public async Task<ClassroomAssignmentAttemptDto> SubmitAssignmentAttemptAsync(Guid classroomAssignmentId, SubmitClassroomAssignmentAttemptRequest request, Guid studentUserId, CancellationToken ct)
    {
        var assignment = await db.ClassroomAssignments.SingleOrDefaultAsync(x => x.Id == classroomAssignmentId, ct)
            ?? throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        var session = await db.ClassroomSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assignment.ClassroomSessionId && x.Status != ClassroomStatus.Cancelled, ct)
            ?? throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        if (session.Status != ClassroomStatus.Open) throw new DomainException("learning.classroom_closed", "The classroom is closed and no longer accepts assignment submissions.");
        var isEnrolled = await db.Enrollments.AsNoTracking().AnyAsync(x => x.StudentUserId == studentUserId && x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active, ct);
        if (!isEnrolled) throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        var now = clock.UtcNow;
        EnsureAssignmentWindow(assignment, now);
        var attempts = await db.ClassroomAssignmentAttempts.Where(x => x.ClassroomAssignmentId == assignment.Id && x.StudentUserId == studentUserId).OrderBy(x => x.AttemptNumber).ToListAsync(ct);
        if (attempts.Any(x => x.IsCorrect)) throw new DomainException("learning.assignment_completed", "The assignment is already completed.");
        if (attempts.Count >= assignment.MaximumAttempts) throw new DomainException("learning.assignment_attempt_limit", "The maximum number of attempts was reached.");
        var puzzle = assignment.PuzzleId.HasValue ? await db.Puzzles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assignment.PuzzleId.Value, ct) : null;
        if (assignment.PuzzleId.HasValue && puzzle is null) throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        var solutionMoves = SnapshotOrCurrent(assignment.PuzzleSolutionMovesSnapshot, puzzle?.SolutionMoves ?? string.Empty);
        var finalMove = SnapshotOrCurrent(assignment.PuzzleFinalMoveSnapshot, puzzle?.FinalMove ?? string.Empty);
        var evaluatesSequence = !string.IsNullOrWhiteSpace(solutionMoves);
        var answer = evaluatesSequence ? NormalizeMoveSequence(request.Answer) : ClassroomAssignmentAttempt.NormalizeAnswer(request.Answer);
        var expected = evaluatesSequence ? NormalizeMoveSequence(solutionMoves) : ClassroomAssignmentAttempt.NormalizeAnswer(finalMove);
        var initialFen = SnapshotOrCurrent(assignment.PuzzleFenSnapshot, puzzle?.Fen ?? string.Empty);
        ClassroomAssignmentProgress? progress = null;
        if (evaluatesSequence && !string.IsNullOrWhiteSpace(initialFen))
        {
            progress = await db.ClassroomAssignmentProgresses.SingleOrDefaultAsync(
                x => x.ClassroomAssignmentId == assignment.Id && x.StudentUserId == studentUserId,
                ct);
            if (progress is null || string.IsNullOrWhiteSpace(progress.Moves))
                throw new DomainException("learning.assignment_progress_required", "Complete the exercise on the board before submitting the attempt.");
            if (NormalizeMoveSequence(progress.Moves) != answer)
                throw new DomainException("learning.assignment_answer_mismatch", "The submitted sequence does not match the moves validated on the exercise board.");
        }
        var isCorrect = answer == expected;
        var attempt = ClassroomAssignmentAttempt.Create(assignment.Id, studentUserId, attempts.Count + 1, answer, isCorrect, now, isCorrect ? assignment.CorrectScore : assignment.IncorrectScore);
        db.ClassroomAssignmentAttempts.Add(attempt);
        // Legacy starts every retry from the exercise's original position. Remove only the
        // current student's validated progress when the attempt is wrong; the attempt itself
        // remains durable for scoring and the next board load returns the immutable snapshot.
        if (!isCorrect && progress is not null) db.ClassroomAssignmentProgresses.Remove(progress);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsDuplicateAssignmentAttempt(exception))
        {
            // Concurrent submissions computed the same next attempt number. The durable attempt wins;
            // the other client must reload before deciding whether another attempt is available.
            throw new DomainException("assignment_attempt.conflict", "The assignment attempt changed while it was being saved.");
        }
        var studentName = await db.Users.AsNoTracking().Where(x => x.Id == studentUserId).Select(x => x.DisplayName).SingleAsync(ct);
        var completed = attempt.IsCorrect || attempt.AttemptNumber >= assignment.MaximumAttempts;
        await realtime.PublishAssignmentAttemptSubmittedAsync(new ClassroomAssignmentAttemptSubmittedDto(session.Id, assignment.Id, studentUserId, studentName, attempt.AttemptNumber, attempt.IsCorrect, attempt.Score, completed, attempt.SubmittedAtUtc), ct);
        return new ClassroomAssignmentAttemptDto(attempt.Id, assignment.Id, attempt.AttemptNumber, attempt.IsCorrect, attempt.Score, assignment.MaximumAttempts - attempt.AttemptNumber, attempt.IsCorrect, attempt.SubmittedAtUtc);
    }

    public async Task<ClassroomExerciseResultsDto?> GetLatestExerciseResultsAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        var session = await db.ClassroomSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == classroomSessionId, ct)
            ?? throw new DomainException("learning.classroom_not_found", "The classroom was not found.");
        if (!await db.Enrollments.AsNoTracking().AnyAsync(x => x.OfferingId == session.OfferingId && x.StudentUserId == studentUserId && x.Status == EnrollmentStatus.Active, ct))
            throw new DomainException("learning.classroom_not_found", "The classroom was not found.");
        var publication = await db.ClassroomExerciseResultPublications.AsNoTracking().Where(x => x.ClassroomSessionId == classroomSessionId).OrderByDescending(x => x.PublishedAtUtc).ThenByDescending(x => x.Id).FirstOrDefaultAsync(ct);
        if (publication is null) return null;
        var results = JsonSerializer.Deserialize<ClassroomExerciseResultItemDto[]>(publication.ResultsJson) ?? [];
        return new ClassroomExerciseResultsDto(publication.Id, publication.ClassroomSessionId, publication.PublishedAtUtc, results);
    }

    public async Task<IReadOnlyCollection<ClassroomActivityRankingDto>> GetLatestActivityRankingsAsync(Guid classroomSessionId, Guid studentUserId, CancellationToken ct)
    {
        var session = await SessionForStudentAsync(classroomSessionId, studentUserId, false, ct);
        var publications = await db.ClassroomExerciseResultPublications.AsNoTracking()
            .Where(x => x.ClassroomSessionId == session.Id && x.CourseActivityId != null)
            .OrderByDescending(x => x.PublishedAtUtc).ThenByDescending(x => x.Id)
            .ToListAsync(ct);
        var latest = publications.GroupBy(x => x.CourseActivityId!.Value).Select(group => group.First()).ToArray();
        if (latest.Length == 0) return [];
        var activityIds = latest.Select(x => x.CourseActivityId!.Value).ToArray();
        var activities = await db.CourseActivities.AsNoTracking().Where(x => activityIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return latest.Select(publication =>
        {
            var activity = activities[publication.CourseActivityId!.Value];
            var results = JsonSerializer.Deserialize<ClassroomActivityRankingItemDto[]>(publication.ResultsJson) ?? [];
            return new ClassroomActivityRankingDto(publication.Id, publication.ClassroomSessionId, activity.Id, activity.Name, publication.ResultType, publication.PublishedAtUtc, results);
        }).ToArray();
    }

    public async Task<ClassroomAssignmentProgressDto> SaveAssignmentProgressMoveAsync(Guid classroomAssignmentId, SaveClassroomAssignmentProgressMoveRequest request, Guid studentUserId, CancellationToken ct)
    {
        var assignment = await db.ClassroomAssignments.SingleOrDefaultAsync(x => x.Id == classroomAssignmentId, ct) ?? throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        var session = await db.ClassroomSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assignment.ClassroomSessionId && x.Status != ClassroomStatus.Cancelled, ct) ?? throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        if (session.Status != ClassroomStatus.Open) throw new DomainException("learning.classroom_closed", "The classroom is closed and no longer accepts assignment progress.");
        if (!await db.Enrollments.AsNoTracking().AnyAsync(x => x.StudentUserId == studentUserId && x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active, ct)) throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        EnsureAssignmentWindow(assignment, clock.UtcNow);
        var attempts = await db.ClassroomAssignmentAttempts.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignment.Id && x.StudentUserId == studentUserId).ToListAsync(ct);
        if (attempts.Any(x => x.IsCorrect)) throw new DomainException("learning.assignment_completed", "The assignment is already completed.");
        if (attempts.Count >= assignment.MaximumAttempts) throw new DomainException("learning.assignment_attempt_limit", "The maximum number of attempts was reached.");
        var puzzle = assignment.PuzzleId.HasValue ? await db.Puzzles.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assignment.PuzzleId.Value, ct) : null;
        if (assignment.PuzzleId.HasValue && puzzle is null) throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        var initialFen = SnapshotOrCurrent(assignment.PuzzleFenSnapshot, puzzle?.Fen ?? string.Empty);
        if (string.IsNullOrWhiteSpace(initialFen)) throw new DomainException("learning.assignment_fen_not_configured", "The assignment has no configured exercise position.");
        var progress = await db.ClassroomAssignmentProgresses.SingleOrDefaultAsync(x => x.ClassroomAssignmentId == assignment.Id && x.StudentUserId == studentUserId, ct);
        if ((progress?.Revision ?? 0) != request.ExpectedRevision)
            throw new DomainException("assignment_progress.conflict", "The exercise position has changed.");
        var currentFen = progress?.CurrentFen ?? initialFen;
        var move = rulesEngine.ApplyMove(currentFen, request.From, request.To, request.Promotion);
        var moves = string.Join(' ', new[] { progress?.Moves, request.From + request.To + (request.Promotion ?? string.Empty) }.Where(x => !string.IsNullOrWhiteSpace(x)));
        if (progress is null) { progress = ClassroomAssignmentProgress.Start(assignment.Id, studentUserId, initialFen, clock.UtcNow); db.ClassroomAssignmentProgresses.Add(progress); }
        progress.ApplyMove(request.ExpectedRevision, move.FenAfter, moves, clock.UtcNow);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsDuplicateAssignmentProgress(exception))
        {
            // Two first moves observed an absent progress row. Only one may establish revision one;
            // the other caller must reload that durable board rather than receive a storage error.
            throw new DomainException("assignment_progress.conflict", "The exercise position has changed.");
        }
        return new ClassroomAssignmentProgressDto(progress.CurrentFen, progress.Moves, progress.Revision);
    }

    public async Task ResetAssignmentProgressAsync(Guid classroomAssignmentId, Guid studentUserId, CancellationToken ct)
    {
        var assignment = await db.ClassroomAssignments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == classroomAssignmentId, ct) ?? throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        var session = await db.ClassroomSessions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == assignment.ClassroomSessionId && x.Status != ClassroomStatus.Cancelled, ct) ?? throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        if (session.Status != ClassroomStatus.Open) throw new DomainException("learning.classroom_closed", "The classroom is closed and no longer accepts assignment progress.");
        if (!await db.Enrollments.AsNoTracking().AnyAsync(x => x.StudentUserId == studentUserId && x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active, ct)) throw new DomainException("learning.assignment_not_found", "The assignment was not found.");
        EnsureAssignmentWindow(assignment, clock.UtcNow);
        var attempts = await db.ClassroomAssignmentAttempts.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignment.Id && x.StudentUserId == studentUserId).ToListAsync(ct);
        if (attempts.Any(x => x.IsCorrect)) throw new DomainException("learning.assignment_completed", "The assignment is already completed.");
        if (attempts.Count >= assignment.MaximumAttempts) throw new DomainException("learning.assignment_attempt_limit", "The maximum number of attempts was reached.");
        var progress = await db.ClassroomAssignmentProgresses.SingleOrDefaultAsync(x => x.ClassroomAssignmentId == classroomAssignmentId && x.StudentUserId == studentUserId, ct);
        if (progress is null) return;
        db.ClassroomAssignmentProgresses.Remove(progress);
        await db.SaveChangesAsync(ct);
    }

    private static string NormalizeMoveSequence(string value) => string.Concat((value ?? string.Empty).ToLowerInvariant().Where(char.IsLetterOrDigit));
    private static string SnapshotOrCurrent(string snapshot, string current) => string.IsNullOrWhiteSpace(snapshot) ? current : snapshot;
    private static void EnsureAssignmentWindow(ClassroomAssignment assignment, DateTimeOffset now)
    {
        if (!assignment.HasStarted(now)) throw new DomainException("learning.assignment_not_started", "The synchronized exercise timer has not started yet.");
        if (assignment.HasExpired(now)) throw new DomainException("learning.assignment_expired", "The synchronized exercise time has expired.");
    }

    public async Task<CourseActivityAttemptDto> StartCourseActivityEvaluationAsync(Guid enrollmentId, Guid activityId, Guid studentUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var access = await EvaluationAccessAsync(enrollmentId, activityId, studentUserId, ct);
        var attempt = await db.CourseActivityAttempts.SingleOrDefaultAsync(x => x.EnrollmentId == enrollmentId && x.CourseActivityId == activityId, ct);
        if (attempt is null)
        {
            var availableQuestions = await db.CourseSheets.AsNoTracking().Where(x => x.ActivityId == access.Activity.Id).OrderBy(x => x.SortOrder).ThenBy(x => x.Id).Select(x => x.Id).ToListAsync(ct);
            if (availableQuestions.Count == 0) throw new DomainException("learning.evaluation_without_questions", "The evaluation has no configured questions.");
            var requestedQuestions = access.Activity.MaximumQuestions.GetValueOrDefault();
            if (requestedQuestions > availableQuestions.Count) throw new DomainException("learning.evaluation_question_count_invalid", "The maximum question count exceeds the configured questions.");
            var selectedCount = requestedQuestions > 0 ? requestedQuestions : availableQuestions.Count;
            for (var index = availableQuestions.Count - 1; index > 0; index--)
            {
                var target = Random.Shared.Next(index + 1);
                (availableQuestions[index], availableQuestions[target]) = (availableQuestions[target], availableQuestions[index]);
            }
            var questionSequence = availableQuestions.Take(selectedCount).ToArray();
            attempt = CourseActivityAttempt.Start(access.Enrollment.Id, access.Activity.Id, clock.UtcNow, access.Activity.EstimatedMinutes, questionSequence);
            db.CourseActivityAttempts.Add(attempt);
            await db.SaveChangesAsync(ct);
        }
        else if (attempt.HasExpired(clock.UtcNow))
        {
            attempt.Finish(clock.UtcNow);
            await db.SaveChangesAsync(ct);
            throw new DomainException("learning.evaluation_expired", "The evaluation time limit has expired.");
        }
        else if (attempt.Status == CourseActivityAttemptStatus.Finished)
        {
            throw new DomainException("learning.evaluation_finished", "The evaluation is already finished.");
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return EvaluationAttemptDto(attempt);
    }

    public async Task<CourseActivityAttemptDto> FinishCourseActivityEvaluationAsync(Guid enrollmentId, Guid activityId, Guid studentUserId, CancellationToken ct)
    {
        _ = await EvaluationAccessAsync(enrollmentId, activityId, studentUserId, ct);
        var attempt = await db.CourseActivityAttempts.SingleOrDefaultAsync(x => x.EnrollmentId == enrollmentId && x.CourseActivityId == activityId, ct)
            ?? throw new DomainException("learning.evaluation_not_started", "The evaluation has not been started.");
        if (!attempt.HasExpired(clock.UtcNow))
        {
            var selectedQuestions = attempt.SelectedQuestionIds();
            var answeredQuestions = await db.LearningContentProgresses.AsNoTracking().CountAsync(x => x.StudentUserId == studentUserId && selectedQuestions.Contains(x.CourseSheetId), ct);
            if (answeredQuestions != selectedQuestions.Count) throw new DomainException("learning.evaluation_incomplete", "Answer every selected question before finishing the evaluation.");
        }
        attempt.Finish(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        return EvaluationAttemptDto(attempt);
    }

    private async Task<EvaluationAccess> EvaluationAccessAsync(Guid enrollmentId, Guid activityId, Guid studentUserId, CancellationToken ct) =>
        await (from enrollment in db.Enrollments
               join offering in db.CourseOfferings on enrollment.OfferingId equals offering.Id
               join module in db.CourseModules on offering.CourseId equals module.CourseId
               join category in db.CourseCategories on module.Id equals category.ModuleId
               join activity in db.CourseActivities on category.Id equals activity.CategoryId
               where enrollment.Id == enrollmentId && enrollment.StudentUserId == studentUserId && enrollment.Status == EnrollmentStatus.Active
                     && activity.Id == activityId && activity.ActivityType == CourseActivityTypes.Test
                     && module.IsVisible && category.IsVisible && activity.IsVisible
               select new EvaluationAccess(enrollment, activity)).SingleOrDefaultAsync(ct)
        ?? throw new DomainException("learning.evaluation_not_found", "The visible evaluation was not found for this active enrollment.");

    private static CourseActivityAttemptDto EvaluationAttemptDto(CourseActivityAttempt attempt) =>
        new(attempt.EnrollmentId, attempt.CourseActivityId, attempt.Status.ToString(), attempt.StartedAtUtc, attempt.ExpiresAtUtc, attempt.FinishedAtUtc, attempt.SelectedQuestionIds());

    public async Task CompleteCourseSheetAsync(Guid courseSheetId, Guid studentUserId, CancellationToken ct)
    {
        var sheetContext = await (from sheet in db.CourseSheets.AsNoTracking()
                                    join activity in db.CourseActivities.AsNoTracking() on sheet.ActivityId equals activity.Id
                                    join category in db.CourseCategories.AsNoTracking() on activity.CategoryId equals category.Id
                                    join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id
                                    join course in db.AcademyCourses.AsNoTracking() on module.CourseId equals course.Id
                                    join offering in db.CourseOfferings.AsNoTracking() on course.Id equals offering.CourseId
                                    join enrollment in db.Enrollments.AsNoTracking() on offering.Id equals enrollment.OfferingId
                                    where sheet.Id == courseSheetId && enrollment.StudentUserId == studentUserId && enrollment.Status == EnrollmentStatus.Active && module.IsVisible && category.IsVisible && activity.IsVisible
                                    select new { sheet.Id, activity.ActivityType }).FirstOrDefaultAsync(ct);
        if (sheetContext is null) throw new DomainException("learning.content_access_denied", "The student has no active enrollment for this visible course sheet.");
        if (sheetContext.ActivityType == CourseActivityTypes.Test || await db.CourseSheetOptions.AsNoTracking().AnyAsync(x => x.CourseSheetId == courseSheetId, ct))
            throw new DomainException("learning.sheet_response_required", "An evaluable sheet must be answered through its configured options.");

        var alreadyCompleted = await db.LearningContentProgresses.AnyAsync(x => x.StudentUserId == studentUserId && x.CourseSheetId == courseSheetId, ct);
        if (alreadyCompleted) return;
        db.LearningContentProgresses.Add(LearningContentProgress.Complete(studentUserId, courseSheetId, clock.UtcNow));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsDuplicateContentProgress(exception))
        {
            // Another request completed the same sheet after the read above. The durable unique index
            // is the authority; completing a sheet has no additional side effect, so a replay succeeds.
            db.ChangeTracker.Clear();
        }
    }

    public async Task<CourseSheetResultDto> SubmitCourseSheetResponseAsync(Guid courseSheetId, SubmitCourseSheetResponseRequest request, Guid studentUserId, CancellationToken ct)
    {
        if (request.EnrollmentId == Guid.Empty) throw new DomainException("learning.enrollment_required", "The enrollment is required to answer an evaluation.");
        var context = await (from sheet in db.CourseSheets
                             join activity in db.CourseActivities on sheet.ActivityId equals activity.Id
                             join category in db.CourseCategories on activity.CategoryId equals category.Id
                             join module in db.CourseModules on category.ModuleId equals module.Id
                             join offering in db.CourseOfferings on module.CourseId equals offering.CourseId
                             join enrollment in db.Enrollments on offering.Id equals enrollment.OfferingId
                             where sheet.Id == courseSheetId && enrollment.Id == request.EnrollmentId && enrollment.StudentUserId == studentUserId && enrollment.Status == EnrollmentStatus.Active && module.IsVisible && category.IsVisible && activity.IsVisible
                             select new { Sheet = sheet, Activity = activity, Enrollment = enrollment }).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("learning.content_access_denied", "The student has no active enrollment for this visible course sheet.");
        if (context.Activity.ActivityType == CourseActivityTypes.Test)
        {
            var evaluation = await db.CourseActivityAttempts.SingleOrDefaultAsync(x => x.EnrollmentId == context.Enrollment.Id && x.CourseActivityId == context.Activity.Id, ct);
            if (evaluation is null || evaluation.Status == CourseActivityAttemptStatus.Pending)
                throw new DomainException("learning.evaluation_not_started", "Start the evaluation before answering.");
            if (evaluation.Status == CourseActivityAttemptStatus.Finished)
                throw new DomainException("learning.evaluation_finished", "The evaluation is already finished.");
            if (!evaluation.SelectedQuestionIds().Contains(courseSheetId))
                throw new DomainException("learning.evaluation_question_not_selected", "The question is not part of this evaluation attempt.");
            if (evaluation.HasExpired(clock.UtcNow))
            {
                evaluation.Finish(clock.UtcNow);
                await db.SaveChangesAsync(ct);
                throw new DomainException("learning.evaluation_expired", "The evaluation time limit has expired.");
            }
        }
        if (await db.CourseSheetResults.AsNoTracking().AnyAsync(x => x.CourseSheetId == courseSheetId && x.EnrollmentId == context.Enrollment.Id, ct))
            throw new DomainException("learning.sheet_already_submitted", "The evaluation question was already answered.");
        var optionIds = request.OptionIds?.Distinct().ToArray() ?? [];
        if (optionIds.Length == 0) throw new DomainException("learning.sheet_response_required", "At least one answer option is required.");
        if (request.ElapsedSeconds < 0 || (context.Activity.EstimatedMinutes > 0 && (long)request.ElapsedSeconds > (long)context.Activity.EstimatedMinutes * 60L)) throw new DomainException("learning.sheet_time_expired", "The activity time limit was exceeded.");
        var options = await db.CourseSheetOptions.AsNoTracking().Where(x => x.CourseSheetId == courseSheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        if (options.Count == 0 || optionIds.Any(id => options.All(x => x.Id != id))) throw new DomainException("learning.sheet_response_invalid", "The answer contains an option outside the sheet.");
        if (context.Sheet.QuestionType == CourseSheetQuestionTypes.SingleChoice && optionIds.Length != 1) throw new DomainException("learning.sheet_single_choice_required", "Single-choice questions accept exactly one option.");
        var correctIds = options.Where(x => x.IsCorrect).Select(x => x.Id).ToHashSet();
        if (correctIds.Count == 0) throw new DomainException("learning.sheet_not_evaluable", "The sheet has no correct answer configured.");
        var isCorrect = optionIds.Length == correctIds.Count && optionIds.All(correctIds.Contains);
        var result = CourseSheetResult.Create(courseSheetId, context.Enrollment.Id, studentUserId, isCorrect ? context.Sheet.Score : 0m, isCorrect, request.ElapsedSeconds, clock.UtcNow);
        db.CourseSheetResults.Add(result);
        db.CourseSheetResponses.AddRange(optionIds.Select(id => CourseSheetResponse.Create(result.Id, id)));
        if (!await db.LearningContentProgresses.AnyAsync(x => x.StudentUserId == studentUserId && x.CourseSheetId == courseSheetId, ct)) db.LearningContentProgresses.Add(LearningContentProgress.Complete(studentUserId, courseSheetId, clock.UtcNow));
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException exception) when (IsDuplicateSheetResult(exception) || IsDuplicateContentProgress(exception))
        {
            throw new DomainException("learning.sheet_already_submitted", "The evaluation question was already answered.");
        }
        return new CourseSheetResultDto(result.Id, result.CourseSheetId, result.EnrollmentId, result.StudentUserId, result.Score, result.IsCorrect, result.ElapsedSeconds, result.SubmittedAtUtc, optionIds);
    }

    public async Task<StudentHomeworkSubmissionDto> SubmitHomeworkAsync(Guid courseSheetId, SubmitHomeworkRequest request, Guid studentUserId, CancellationToken ct)
    {
        if (request.EnrollmentId == Guid.Empty) throw new DomainException("learning.enrollment_required", "The enrollment is required to submit homework.");
        var access = await (from sheet in db.CourseSheets.AsNoTracking()
                            join activity in db.CourseActivities.AsNoTracking() on sheet.ActivityId equals activity.Id
                            join category in db.CourseCategories.AsNoTracking() on activity.CategoryId equals category.Id
                            join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id
                            join offering in db.CourseOfferings.AsNoTracking() on module.CourseId equals offering.CourseId
                            join enrollment in db.Enrollments.AsNoTracking() on offering.Id equals enrollment.OfferingId
                            where sheet.Id == courseSheetId && enrollment.Id == request.EnrollmentId && enrollment.StudentUserId == studentUserId
                                  && enrollment.Status == EnrollmentStatus.Active && activity.ActivityType == CourseActivityTypes.Homework
                                  && module.IsVisible && category.IsVisible && activity.IsVisible
                            select new { EnrollmentId = enrollment.Id, SheetId = sheet.Id }).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("learning.homework_not_found", "The visible homework was not found for this active enrollment.");
        if (await db.CourseHomeworkSubmissions.AsNoTracking().AnyAsync(x => x.EnrollmentId == access.EnrollmentId && x.CourseSheetId == access.SheetId, ct))
            throw new DomainException("learning.homework_already_submitted", "The homework file was already submitted.");
        var submission = CourseHomeworkSubmission.Submit(access.EnrollmentId, access.SheetId, request.FileKey, request.FileName, request.ContentType, request.FileSize, clock.UtcNow);
        db.CourseHomeworkSubmissions.Add(submission);
        if (!await db.LearningContentProgresses.AnyAsync(x => x.StudentUserId == studentUserId && x.CourseSheetId == courseSheetId, ct))
            db.LearningContentProgresses.Add(LearningContentProgress.Complete(studentUserId, courseSheetId, clock.UtcNow));
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException exception) when (exception.InnerException?.Message.Contains("IX_CourseHomeworkSubmissions_EnrollmentId_CourseSheetId", StringComparison.OrdinalIgnoreCase) == true)
        { throw new DomainException("learning.homework_already_submitted", "The homework file was already submitted."); }
        return StudentHomeworkDto(submission);
    }

    public async Task<HomeworkFileReferenceDto> GetMyHomeworkFileAsync(Guid submissionId, Guid studentUserId, CancellationToken ct)
    {
        var file = await (from submission in db.CourseHomeworkSubmissions.AsNoTracking()
                          join enrollment in db.Enrollments.AsNoTracking() on submission.EnrollmentId equals enrollment.Id
                          where submission.Id == submissionId && enrollment.StudentUserId == studentUserId && enrollment.Status == EnrollmentStatus.Active
                          select new HomeworkFileReferenceDto(submission.FileKey, submission.FileName, submission.ContentType)).SingleOrDefaultAsync(ct);
        return file ?? throw new DomainException("learning.homework_file_not_found", "The homework file was not found.");
    }

    public async Task<HomeworkFileReferenceDto> GetCourseMaterialFileAsync(Guid courseSheetId, Guid studentUserId, CancellationToken ct)
    {
        var file = await (from sheet in db.CourseSheets.AsNoTracking()
                          join activity in db.CourseActivities.AsNoTracking() on sheet.ActivityId equals activity.Id
                          join category in db.CourseCategories.AsNoTracking() on activity.CategoryId equals category.Id
                          join module in db.CourseModules.AsNoTracking() on category.ModuleId equals module.Id
                          join offering in db.CourseOfferings.AsNoTracking() on module.CourseId equals offering.CourseId
                          join enrollment in db.Enrollments.AsNoTracking() on offering.Id equals enrollment.OfferingId
                          where sheet.Id == courseSheetId && enrollment.StudentUserId == studentUserId && enrollment.Status == EnrollmentStatus.Active
                                && activity.ActivityType == CourseActivityTypes.Homework && module.IsVisible && category.IsVisible && activity.IsVisible
                                && sheet.AttachmentPath != null && sheet.AttachmentFileName != null && sheet.AttachmentContentType != null
                          select new HomeworkFileReferenceDto(sheet.AttachmentPath!, sheet.AttachmentFileName!, sheet.AttachmentContentType!)).FirstOrDefaultAsync(ct);
        return file ?? throw new DomainException("learning.course_material_not_found", "The course material was not found.");
    }

    private static StudentHomeworkSubmissionDto StudentHomeworkDto(CourseHomeworkSubmission submission) =>
        new(submission.Id, submission.Status.ToString(), submission.FileName, submission.ContentType, submission.FileSize, submission.SubmittedAtUtc, submission.ReviewedAtUtc,
            submission.Status == CourseHomeworkSubmissionStatus.Reviewed ? submission.Score : null,
            submission.Status == CourseHomeworkSubmissionStatus.Reviewed ? submission.Feedback : null);

    public Task<EnrollmentDto> EnrollInPublicOfferingAsync(Guid offeringId, Guid studentUserId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => EnrollInPublicOfferingCoreAsync(offeringId, studentUserId, ct), ct);

    public async Task<IReadOnlyCollection<PublicAcademyMembershipDto>> ListMyAcademyMembershipsAsync(Guid userId, CancellationToken ct) =>
        await db.Academies.AsNoTracking()
            .Where(academy => academy.IsActive && (academy.OwnerUserId == userId
                || db.AcademyMemberships.Any(membership => membership.AcademyId == academy.Id && membership.UserId == userId && membership.LeftAtUtc == null)))
            .OrderByDescending(academy => academy.OwnerUserId == userId
                ? academy.CreatedAtUtc
                : db.AcademyMemberships.Where(membership => membership.AcademyId == academy.Id && membership.UserId == userId && membership.LeftAtUtc == null).Select(membership => membership.JoinedAtUtc).First())
            .ThenBy(academy => academy.Name)
            .Select(academy => new PublicAcademyMembershipDto(
                academy.Id,
                academy.Name,
                academy.Description,
                academy.PublicLogoPath,
                academy.OwnerUserId == userId
                    ? academy.CreatedAtUtc
                    : db.AcademyMemberships.Where(membership => membership.AcademyId == academy.Id && membership.UserId == userId && membership.LeftAtUtc == null).Select(membership => membership.JoinedAtUtc).First(),
                academy.OwnerUserId == userId
                    ? "Owner"
                    : db.AcademyMemberships.Where(membership => membership.AcademyId == academy.Id && membership.UserId == userId && membership.LeftAtUtc == null).Select(membership => membership.IsTeacher).First()
                        ? "Teacher"
                        : "Member"))
            .ToArrayAsync(ct);

    public async Task<PublicAcademyMembershipStateDto> GetAcademyMembershipStateAsync(Guid academyId, Guid userId, CancellationToken ct)
    {
        var academy = await db.Academies.AsNoTracking().SingleOrDefaultAsync(x => x.Id == academyId && x.IsActive, ct)
            ?? throw new DomainException("learning.academy_not_available", "The academy is not publicly available.");
        if (academy.OwnerUserId == userId) return new PublicAcademyMembershipStateDto("Owner");
        if (await db.AcademyMemberships.AsNoTracking().AnyAsync(x => x.AcademyId == academyId && x.UserId == userId && x.IsTeacher && x.LeftAtUtc == null, ct))
            return new PublicAcademyMembershipStateDto("Teacher");
        var active = await db.AcademyMemberships.AsNoTracking().AnyAsync(x => x.AcademyId == academyId && x.UserId == userId && x.LeftAtUtc == null, ct);
        return new PublicAcademyMembershipStateDto(active ? "Active" : "Available");
    }

    public async Task<PublicAcademyMembershipDto> JoinAcademyAsync(Guid academyId, Guid userId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var academy = await db.Academies.SingleOrDefaultAsync(x => x.Id == academyId && x.IsActive, ct)
            ?? throw new DomainException("learning.academy_not_available", "The academy is not publicly available.");
        if (academy.OwnerUserId == userId || await db.AcademyMemberships.AsNoTracking().AnyAsync(x => x.AcademyId == academyId && x.UserId == userId && x.IsTeacher && x.LeftAtUtc == null, ct))
            throw new DomainException("academy_membership.staff_forbidden", "Owners and teachers already belong to the academy through their role.");
        if (!await db.Users.AsNoTracking().AnyAsync(x => x.Id == userId && x.IsActive, ct))
            throw new DomainException("academy_membership.user_not_found", "The active user was not found.");
        var membership = await db.AcademyMemberships.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.UserId == userId, ct);
        if (membership is null)
        {
            membership = AcademyMembership.Join(academyId, userId, clock.UtcNow);
            db.AcademyMemberships.Add(membership);
        }
        else if (membership.LeftAtUtc is not null) membership.Reactivate(clock.UtcNow);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new PublicAcademyMembershipDto(academy.Id, academy.Name, academy.Description, academy.PublicLogoPath, membership.JoinedAtUtc, "Member");
    }

    public async Task LeaveAcademyAsync(Guid academyId, Guid userId, CancellationToken ct)
    {
        var membership = await db.AcademyMemberships.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.UserId == userId && x.LeftAtUtc == null, ct);
        if (membership is null) return;
        if (membership.IsTeacher) throw new DomainException("academy_membership.teacher_cannot_leave", "Remove the academy teacher assignment before leaving the academy.");
        membership.Leave(clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PublicAcademyOfferingEnrollmentStateDto> GetPublicOfferingEnrollmentStateAsync(Guid offeringId, Guid studentUserId, CancellationToken ct)
    {
        var offering = await db.CourseOfferings.AsNoTracking().SingleOrDefaultAsync(x => x.Id == offeringId, ct)
            ?? throw new DomainException("learning.offering_not_found", "The public offering was not found.");
        var canView = offering.IsPublic && offering.Status == OfferingStatus.Open && offering.EndsAtUtc > clock.UtcNow
            && await db.Academies.AsNoTracking().AnyAsync(x => x.Id == offering.AcademyId && x.IsActive, ct)
            && await db.AcademyCourses.AsNoTracking().AnyAsync(x => x.Id == offering.CourseId && x.AcademyId == offering.AcademyId && x.IsActive, ct);
        if (!canView) throw new DomainException("learning.offering_not_available", "The offering is not available for enrollment.");

        var academy = await db.Academies.AsNoTracking().SingleAsync(x => x.Id == offering.AcademyId, ct);
        if (academy.OwnerUserId == studentUserId) return new PublicAcademyOfferingEnrollmentStateDto("Owner");
        if (await db.AcademyMemberships.AsNoTracking().AnyAsync(x => x.AcademyId == offering.AcademyId && x.UserId == studentUserId && x.IsTeacher && x.LeftAtUtc == null, ct)) return new PublicAcademyOfferingEnrollmentStateDto("Teacher");

        var enrollment = await db.Enrollments.AsNoTracking().SingleOrDefaultAsync(x => x.OfferingId == offeringId && x.StudentUserId == studentUserId, ct);
        return new PublicAcademyOfferingEnrollmentStateDto(enrollment?.Status.ToString() ?? "Available");
    }

    private async Task<EnrollmentDto> EnrollInPublicOfferingCoreAsync(Guid offeringId, Guid studentUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var offering = await db.CourseOfferings.SingleOrDefaultAsync(x => x.Id == offeringId, ct)
            ?? throw new DomainException("learning.offering_not_found", "The public offering was not found.");
        var canEnroll = await db.Academies.AsNoTracking().AnyAsync(x => x.Id == offering.AcademyId && x.IsActive, ct)
            && await db.AcademyCourses.AsNoTracking().AnyAsync(x => x.Id == offering.CourseId && x.AcademyId == offering.AcademyId && x.IsActive, ct)
            && offering.IsPublic && offering.Status == OfferingStatus.Open && offering.EndsAtUtc > clock.UtcNow;
        if (!canEnroll) throw new DomainException("learning.offering_not_available", "The offering is not available for enrollment.");

        var academy = await db.Academies.AsNoTracking().SingleAsync(x => x.Id == offering.AcademyId, ct);
        if (academy.OwnerUserId == studentUserId || await db.AcademyMemberships.AsNoTracking().AnyAsync(x => x.AcademyId == offering.AcademyId && x.UserId == studentUserId && x.IsTeacher && x.LeftAtUtc == null, ct)) throw new DomainException("learning.staff_cannot_enroll", "The academy owner and academy teachers cannot enroll as students.");
        var student = await db.Users.Include(x => x.Roles).SingleOrDefaultAsync(x => x.Id == studentUserId && x.IsActive, ct)
            ?? throw new DomainException("learning.student_not_found", "The active student was not found.");
        var existing = await db.Enrollments.SingleOrDefaultAsync(x => x.OfferingId == offeringId && x.StudentUserId == studentUserId, ct);
        if (existing is not null) return new EnrollmentDto(existing.Id, existing.AcademyId, existing.OfferingId, existing.StudentUserId, student.DisplayName, student.Email, existing.Status.ToString(), existing.Amount, existing.AvailableSessions, existing.CreatedAtUtc);
        if (offering.Capacity > 0 && await db.Enrollments.AsNoTracking().CountAsync(x => x.OfferingId == offeringId && (x.Status == EnrollmentStatus.Active || x.Status == EnrollmentStatus.Pending), ct) >= offering.Capacity) throw new DomainException("learning.offering_full", "The offering has reached its capacity.");

        var enrollment = Enrollment.Create(offering.AcademyId, offering.Id, student.Id, offering.Amount, offering.SessionCount, clock.UtcNow);
        if (student.Roles.All(item => item.Role != SystemRole.Student))
            db.Add(UserRoleAssignment.Create(student.Id, SystemRole.Student, clock.UtcNow));
        db.Enrollments.Add(enrollment);
        var academyMembership = await db.AcademyMemberships.SingleOrDefaultAsync(x => x.AcademyId == offering.AcademyId && x.UserId == student.Id, ct);
        if (academyMembership is null) db.AcademyMemberships.Add(AcademyMembership.Join(offering.AcademyId, student.Id, clock.UtcNow));
        else if (academyMembership.LeftAtUtc is not null) academyMembership.Reactivate(clock.UtcNow);
        if (offering.PaymentMode == OfferingPaymentMode.Subscription)
            db.EnrollmentSubscriptions.Add(EnrollmentSubscription.Create(enrollment.Id, enrollment.AcademyId, enrollment.StudentUserId, enrollment.Amount, offering.PaymentFrequency!.Value, offering.PaymentFrequencyUnit!.Value, clock.UtcNow));
        var ownerNotification = UserNotification.Create(
            academy.OwnerUserId,
            "academy.enrollment_created",
            "Nueva matrícula",
            $"{student.DisplayName} se inscribió en {offering.Name}.",
            "/admin/academias",
            clock.UtcNow);
        db.UserNotifications.Add(ownerNotification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(ownerNotification, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new EnrollmentDto(enrollment.Id, enrollment.AcademyId, enrollment.OfferingId, enrollment.StudentUserId, student.DisplayName, student.Email, enrollment.Status.ToString(), enrollment.Amount, enrollment.AvailableSessions, enrollment.CreatedAtUtc);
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

    private static bool IsDuplicateContentProgress(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_ContentProgresses_StudentUserId_CourseSheetId", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsDuplicateSheetResult(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_CourseSheetResults_EnrollmentId_CourseSheetId", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsDuplicateAssignmentProgress(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_ClassroomAssignmentProgresses_ClassroomAssignmentId_StudentUserId", StringComparison.OrdinalIgnoreCase) == true;

    private static bool IsDuplicateAssignmentAttempt(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_ClassroomAssignmentAttempts_ClassroomAssignmentId_StudentUserId_AttemptNumber", StringComparison.OrdinalIgnoreCase) == true;

    public Task CancelMyEnrollmentAsync(Guid offeringId, Guid studentUserId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(async () =>
        {
            await CancelMyEnrollmentCoreAsync(offeringId, studentUserId, ct);
            return true;
        }, ct);

    private async Task CancelMyEnrollmentCoreAsync(Guid offeringId, Guid studentUserId, CancellationToken ct)
    {
        // Cancellation and manual-payment submission share the enrollment/payment pair.  Keep the
        // reads and state change in the same serializable boundary so a financial reference can
        // never be committed for an enrollment which has concurrently become Cancelled.
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.OfferingId == offeringId && x.StudentUserId == studentUserId, ct)
            ?? throw new DomainException("learning.enrollment_not_found", "The enrollment was not found.");
        // A repeated request can occur when the client loses the successful response.
        // Treat the already-cancelled state as a completed command, rather than making a
        // student guess whether the first request reached the server.
        if (enrollment.Status == EnrollmentStatus.Cancelled) return;
        var offering = await db.CourseOfferings.SingleAsync(x => x.Id == offeringId, ct);
        if (offering.StartsAtUtc <= clock.UtcNow || await db.ClassroomAttendances.AnyAsync(x => x.StudentUserId == studentUserId && db.ClassroomSessions.Any(session => session.Id == x.ClassroomSessionId && session.OfferingId == offeringId), ct)) throw new DomainException("learning.enrollment_cannot_cancel", "Enrollment can only be cancelled before the course starts and before attendance exists.");
        if (await db.EnrollmentPayments.AsNoTracking().AnyAsync(x => x.EnrollmentId == enrollment.Id && x.Status != PaymentStatus.Rejected, ct))
            throw new DomainException("learning.enrollment_cannot_cancel", "An enrollment with a submitted or approved payment cannot be cancelled without financial review.");
        var subscription = await db.EnrollmentSubscriptions.SingleOrDefaultAsync(x => x.EnrollmentId == enrollment.Id, ct);
        if (subscription is not null)
            subscription.CancelBeforeProviderRegistration(clock.UtcNow);
        enrollment.Cancel();
        var academy = await db.Academies.AsNoTracking().SingleAsync(x => x.Id == enrollment.AcademyId, ct);
        var student = await db.Users.AsNoTracking().SingleAsync(x => x.Id == studentUserId, ct);
        var ownerNotification = UserNotification.Create(
            academy.OwnerUserId,
            "academy.enrollment_cancelled",
            "Matrícula cancelada",
            $"{student.DisplayName} se retiró de {offering.Name}.",
            "/admin/academias",
            clock.UtcNow);
        db.UserNotifications.Add(ownerNotification);
        db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(ownerNotification, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }

    public async Task<IReadOnlyCollection<StudentPaymentDto>> ListMyPaymentsAsync(Guid studentUserId, CancellationToken ct)
    {
        var rows = await (from enrollment in db.Enrollments.AsNoTracking()
                          join offering in db.CourseOfferings.AsNoTracking() on enrollment.OfferingId equals offering.Id
                          join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
                          join academy in db.Academies.AsNoTracking() on enrollment.AcademyId equals academy.Id
                          join profile in db.AcademyPaymentProfiles.AsNoTracking() on academy.Id equals profile.AcademyId into profiles
                          from profile in profiles.DefaultIfEmpty()
                          let payment = db.EnrollmentPayments.AsNoTracking().Where(item => item.EnrollmentId == enrollment.Id).OrderByDescending(item => item.SubmittedAtUtc).FirstOrDefault()
                          join subscription in db.EnrollmentSubscriptions.AsNoTracking() on enrollment.Id equals subscription.EnrollmentId into subscriptions
                          from subscription in subscriptions.DefaultIfEmpty()
                          // Payment and subscription history remains visible after a local cancellation.
                          // It is an audit trail, not an entitlement: learning access continues to query Active only.
                          where enrollment.StudentUserId == studentUserId && enrollment.Amount > 0
                          orderby enrollment.CreatedAtUtc descending
                          select new { Enrollment = enrollment, Offering = offering, Course = course, Academy = academy, Profile = profile, Payment = payment, Subscription = subscription }).ToListAsync(ct);
        return rows.Select(row => new StudentPaymentDto(row.Enrollment.Id, row.Academy.Name, row.Offering.Name, row.Enrollment.Amount, row.Enrollment.Status.ToString(), row.Payment == null ? null : row.Payment.Id, row.Payment == null ? null : row.Payment.Status.ToString(), row.Payment?.Reference, row.Payment?.PublicProofUrl, row.Payment?.ReviewNote ?? string.Empty, row.Payment?.SubmittedAtUtc, row.Payment?.ReviewedAtUtc, PaymentProfile(row.Profile), row.Subscription?.Status.ToString(), row.Subscription?.Frequency, row.Subscription?.FrequencyUnit.ToString(), !string.IsNullOrEmpty(row.Payment?.ManagedProofKey), row.Offering.Id, row.Enrollment.Status == EnrollmentStatus.Pending && row.Subscription?.Status == SubscriptionStatus.PendingProvider && string.IsNullOrEmpty(row.Subscription.ExternalSubscriptionId), row.Course.Name, row.Subscription is null ? null : row.Offering.SessionCount, row.Subscription?.CreatedAtUtc, row.Subscription?.UpdatedAtUtc, row.Subscription?.CancellationNote)).ToArray();
    }

    public Task<StudentPaymentDto> SubmitEnrollmentPaymentAsync(SubmitEnrollmentPaymentRequest request, Guid studentUserId, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => SubmitEnrollmentPaymentCoreAsync(request, studentUserId, ct), ct);

    public Task<ProviderCheckoutDto> CreateProviderCheckoutAsync(Guid enrollmentId, Guid studentUserId, CancellationToken ct) =>
        mercadoPago.CreateCheckoutAsync(enrollmentId, studentUserId, ct);

    private async Task<StudentPaymentDto> SubmitEnrollmentPaymentCoreAsync(SubmitEnrollmentPaymentRequest request, Guid studentUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.Id == request.EnrollmentId && x.StudentUserId == studentUserId, ct)
            ?? throw new DomainException("payment.enrollment_not_found", "The enrollment was not found.");
        if (enrollment.Status != EnrollmentStatus.Pending || enrollment.Amount <= 0) throw new DomainException("payment.enrollment_not_payable", "Only pending paid enrollments can receive a payment reference.");
        if (await db.EnrollmentSubscriptions.AsNoTracking().AnyAsync(x => x.EnrollmentId == enrollment.Id, ct))
            throw new DomainException("payment.subscription_requires_provider", "Subscription payments require the configured payment provider.");
        var payment = await db.EnrollmentPayments.SingleOrDefaultAsync(x => x.EnrollmentId == enrollment.Id, ct);
        if (payment is null)
        {
            payment = EnrollmentPayment.Submit(enrollment.Id, enrollment.AcademyId, studentUserId, enrollment.Amount, request.Reference, request.ProofUrl, clock.UtcNow, request.ManagedProofKey);
            db.EnrollmentPayments.Add(payment);
        }
        else if (payment.Status == PaymentStatus.Rejected)
        {
            payment.Resubmit(request.Reference, request.ProofUrl, clock.UtcNow, request.ManagedProofKey);
        }
        else if (payment.Status == PaymentStatus.Submitted)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return (await ListMyPaymentsAsync(studentUserId, ct)).Single(x => x.EnrollmentId == enrollment.Id);
        }
        else throw new DomainException("payment.already_approved", "The enrollment payment is already approved.");
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return (await ListMyPaymentsAsync(studentUserId, ct)).Single(x => x.EnrollmentId == enrollment.Id);
    }

    private async Task<ClassroomSession> SessionForStudentAsync(Guid classroomSessionId, Guid studentUserId, bool requireOpen, CancellationToken ct)
    {
        var session = await db.ClassroomSessions.SingleOrDefaultAsync(x => x.Id == classroomSessionId && x.Status != ClassroomStatus.Cancelled, ct)
            ?? throw new DomainException("learning.classroom_not_found", "The classroom session was not found.");
        if (requireOpen && session.Status != ClassroomStatus.Open)
            throw new DomainException("classroom_message.classroom_not_open", "The classroom must be open to send messages.");
        if (!await db.Enrollments.AsNoTracking().AnyAsync(x => x.StudentUserId == studentUserId && x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active, ct))
            throw new DomainException("learning.classroom_not_found", "The classroom session was not found.");
        return session;
    }

    private IQueryable<ClassroomMessageDto> MessageQuery(Guid sessionId, Guid? messageId = null) => from message in db.ClassroomMessages.AsNoTracking()
                                                               join sender in db.Users.AsNoTracking() on message.SenderUserId equals sender.Id
        where message.ClassroomSessionId == sessionId && message.SentAtUtc >= messageModeration.RetainedSince(clock.UtcNow) && (!messageId.HasValue || message.Id == messageId.Value)
                                                               orderby message.SentAtUtc ascending, message.Id
                                                               select new ClassroomMessageDto(message.Id, message.ClassroomSessionId, message.SenderUserId, sender.DisplayName, message.Body, message.SentAtUtc, message.AttachmentKey, message.AttachmentFileName, message.AttachmentContentType);

    private static bool IsDuplicateMessageCommand(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_ClassroomMessages_ClassroomSessionId_SenderUserId_CommandId", StringComparison.OrdinalIgnoreCase) == true;

    private AcademyPaymentProfileDto PaymentProfile(AcademyPaymentProfile? profile) => profile is null
        ? new AcademyPaymentProfileDto(string.Empty, string.Empty, string.Empty, string.Empty)
        : new AcademyPaymentProfileDto(Unprotect(profile.AccountHolder), Unprotect(profile.AccountNumber), Unprotect(profile.InterbankCode), Unprotect(profile.BinanceWallet));
    private string Unprotect(string value) => string.IsNullOrEmpty(value) ? string.Empty : fieldProtector.Unprotect(value);

    public async Task<IReadOnlyCollection<StudentEnrollmentDto>> ListMyLearningAsync(Guid studentUserId, CancellationToken ct)
    {
        var enrollments = await db.Enrollments.AsNoTracking().Where(x => x.StudentUserId == studentUserId && x.Status == EnrollmentStatus.Active).OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
        if (enrollments.Count == 0) return Array.Empty<StudentEnrollmentDto>();
        var offeringIds = enrollments.Select(x => x.OfferingId).ToArray();
        var offerings = await db.CourseOfferings.AsNoTracking().Where(x => offeringIds.Contains(x.Id)).ToListAsync(ct);
        var courseIds = offerings.Select(x => x.CourseId).Distinct().ToArray();
        var academyIds = offerings.Select(x => x.AcademyId).Distinct().ToArray();
        var courses = await db.AcademyCourses.AsNoTracking().Where(x => courseIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var academies = await db.Academies.AsNoTracking().Where(x => academyIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var modules = await db.CourseModules.AsNoTracking().Where(x => courseIds.Contains(x.CourseId) && x.IsVisible).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var moduleIds = modules.Select(x => x.Id).ToArray();
        var categories = await db.CourseCategories.AsNoTracking().Where(x => moduleIds.Contains(x.ModuleId) && x.IsVisible).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var categoryIds = categories.Select(x => x.Id).ToArray();
        var activities = await db.CourseActivities.AsNoTracking().Where(x => categoryIds.Contains(x.CategoryId) && x.IsVisible).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToArray();
        var enrollmentIds = enrollments.Select(x => x.Id).ToArray();
        var activityAttempts = await db.CourseActivityAttempts.Where(x => enrollmentIds.Contains(x.EnrollmentId) && activityIds.Contains(x.CourseActivityId)).ToListAsync(ct);
        var expiredAttempts = activityAttempts.Where(x => x.HasExpired(clock.UtcNow)).ToArray();
        foreach (var attempt in expiredAttempts) attempt.Finish(clock.UtcNow);
        if (expiredAttempts.Length > 0) await db.SaveChangesAsync(ct);
        var sheets = await db.CourseSheets.AsNoTracking().Where(x => activityIds.Contains(x.ActivityId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray();
        var sheetOptions = await db.CourseSheetOptions.AsNoTracking().Where(x => sheetIds.Contains(x.CourseSheetId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var homeworkSubmissions = await db.CourseHomeworkSubmissions.AsNoTracking().Where(x => enrollmentIds.Contains(x.EnrollmentId) && sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var completedSheetIds = sheetIds.Length == 0
            ? new HashSet<Guid>()
            : (await db.LearningContentProgresses.AsNoTracking().Where(x => x.StudentUserId == studentUserId && sheetIds.Contains(x.CourseSheetId)).Select(x => x.CourseSheetId).ToListAsync(ct)).ToHashSet();
        var sheetResults = sheetIds.Length == 0
            ? []
            : await db.CourseSheetResults.AsNoTracking().Where(x => x.StudentUserId == studentUserId && sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var sessions = await db.ClassroomSessions.AsNoTracking().Where(x => offeringIds.Contains(x.OfferingId) && x.Status != ClassroomStatus.Cancelled).OrderBy(x => x.StartsAtUtc).ToListAsync(ct);
        var sessionIds = sessions.Select(x => x.Id).ToArray();
        var assignments = await db.ClassroomAssignments.AsNoTracking().Where(x => sessionIds.Contains(x.ClassroomSessionId)).ToListAsync(ct);
        var attendances = await db.ClassroomAttendances.AsNoTracking().Where(x => sessionIds.Contains(x.ClassroomSessionId) && x.StudentUserId == studentUserId).ToListAsync(ct);
        var assignmentIds = assignments.Select(x => x.Id).ToArray();
        var assignmentAttempts = await db.ClassroomAssignmentAttempts.AsNoTracking().Where(x => assignmentIds.Contains(x.ClassroomAssignmentId) && x.StudentUserId == studentUserId).ToListAsync(ct);
        var assignmentRubricCriteria = await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => assignmentIds.Contains(x.ClassroomAssignmentId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var assignmentAttemptRubricScores = await db.ClassroomAssignmentAttemptRubricScores.AsNoTracking().Where(x => assignmentAttempts.Select(attempt => attempt.Id).Contains(x.ClassroomAssignmentAttemptId)).ToListAsync(ct);
        var assignmentProgresses = await db.ClassroomAssignmentProgresses.AsNoTracking().Where(x => assignmentIds.Contains(x.ClassroomAssignmentId) && x.StudentUserId == studentUserId).ToDictionaryAsync(x => x.ClassroomAssignmentId, ct);
        var puzzleIds = assignments.Where(x => x.PuzzleId.HasValue).Select(x => x.PuzzleId!.Value).Distinct().ToArray();
        var puzzles = await db.Puzzles.AsNoTracking().Where(x => puzzleIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        return enrollments.Select(enrollment =>
        {
            var offering = offerings.Single(x => x.Id == enrollment.OfferingId);
            var sessionDtos = sessions.Where(x => x.OfferingId == offering.Id).Select(session => { var attendance = attendances.SingleOrDefault(x => x.ClassroomSessionId == session.Id); var meetingUrl = session.Status == ClassroomStatus.Open && session.IsTransmissionActive ? session.PublicMeetingUrl(jitsi.Value.Domain) ?? string.Empty : string.Empty; int? arrivalMinutes = attendance?.JoinedAtUtc is { } joinedAt ? ClassroomAttendanceTiming.ArrivalMinutes(session.StartsAtUtc, joinedAt) : null; var arrivalStatus = attendance?.JoinedAtUtc is { } arrivalAt ? ClassroomAttendanceTiming.Classify(session.StartsAtUtc, arrivalAt).ToString() : null; return new StudentClassroomSessionDto(session.Id, session.StartsAtUtc, session.EndsAtUtc, session.Status.ToString(), meetingUrl, attendance?.JoinedAtUtc, attendance?.LeftAtUtc, assignments.Where(x => x.ClassroomSessionId == session.Id && (!x.PuzzleId.HasValue || puzzles.ContainsKey(x.PuzzleId.Value))).Select(x => { var puzzle = x.PuzzleId.HasValue ? puzzles[x.PuzzleId.Value] : null; var attempts = assignmentAttempts.Where(attempt => attempt.ClassroomAssignmentId == x.Id).ToArray(); var latestAttempt = attempts.OrderByDescending(attempt => attempt.SubmittedAtUtc).FirstOrDefault(); var feedback = attempts.OrderByDescending(attempt => attempt.FeedbackUpdatedAtUtc).Select(attempt => attempt.TeacherFeedback).FirstOrDefault() ?? string.Empty; assignmentProgresses.TryGetValue(x.Id, out var progress); var rubric = assignmentRubricCriteria.Where(criterion => criterion.ClassroomAssignmentId == x.Id).Select(criterion => new ClassroomAssignmentRubricCriterionDto(criterion.Id, criterion.Name, criterion.Description, criterion.MaximumScore, criterion.SortOrder)).ToArray(); var scoredRubric = latestAttempt is null ? [] : assignmentRubricCriteria.Where(criterion => criterion.ClassroomAssignmentId == x.Id).Select(criterion => { var score = assignmentAttemptRubricScores.SingleOrDefault(value => value.ClassroomAssignmentAttemptId == latestAttempt.Id && value.ClassroomAssignmentRubricCriterionId == criterion.Id); return new ClassroomAssignmentAttemptRubricScoreDto(criterion.Id, criterion.Name, criterion.Description, criterion.MaximumScore, score?.Score ?? 0m, score?.Feedback ?? string.Empty, score?.UpdatedAtUtc); }).ToArray(); var initialFen = SnapshotOrCurrent(x.PuzzleFenSnapshot, puzzle?.Fen ?? string.Empty); return new StudentAssignmentDto(x.Id, SnapshotOrCurrent(x.PuzzleCodeSnapshot, puzzle?.Code ?? string.Empty), SnapshotOrCurrent(x.PuzzleNameSnapshot, puzzle?.Name ?? string.Empty), x.DueAtUtc, x.MaximumAttempts, attempts.Length, attempts.Any(attempt => attempt.IsCorrect), feedback, x.CorrectScore, x.IncorrectScore, SnapshotOrCurrent(x.PuzzleHintSnapshot, puzzle?.Hint ?? string.Empty), SnapshotOrCurrent(x.PuzzleInitialMoveSnapshot, puzzle?.InitialMove ?? string.Empty), initialFen, progress?.CurrentFen ?? initialFen, progress?.Moves ?? string.Empty, progress?.Revision ?? 0, x.Instructions, rubric, latestAttempt?.Score, scoredRubric, x.Source, x.PuzzlePgnSnapshot, x.BoardFenSnapshot, x.BoardPgnSnapshot, x.BoardPgnSelectedPathSnapshot, x.BoardRevisionSnapshot, x.StartsAtUtc, x.DurationMinutes); }).ToArray(), arrivalMinutes, arrivalStatus, session.IsTransmissionActive, session.TransmissionStartedAtUtc, session.TransmissionEndedAtUtc); }).ToArray();
            // Audio participation is independent from screen/video transmission. An enrolled
            // student still needs the issued room while the classroom is open so an accepted
            // microphone invitation can connect to Jitsi and toggle the local microphone.
            sessionDtos = sessionDtos.Select(dto =>
            {
                var session = sessions.Single(item => item.Id == dto.Id);
                return session.Status == ClassroomStatus.Open
                    ? dto with { MeetingUrl = session.PublicMeetingUrl(jitsi.Value.Domain) ?? string.Empty }
                    : dto;
            }).ToArray();
            IReadOnlyCollection<CourseContentModuleDto> content = sessions.Any(session => session.OfferingId == offering.Id && session.Status == ClassroomStatus.Open)
                ? modules.Where(module => module.CourseId == offering.CourseId).Select(module => new CourseContentModuleDto(
                module.Id, module.Name, module.SortOrder, module.IsVisible,
                categories.Where(category => category.ModuleId == module.Id).Select(category => new CourseCategoryDto(
                    category.Id, category.Name, category.Description, category.SortOrder, category.IsVisible,
                    activities.Where(activity => activity.CategoryId == category.Id).Select(activity =>
                    {
                        var attempt = activityAttempts.SingleOrDefault(x => x.EnrollmentId == enrollment.Id && x.CourseActivityId == activity.Id);
                        var activitySheets = sheets.Where(sheet => sheet.ActivityId == activity.Id).ToArray();
                        if (activity.ActivityType == CourseActivityTypes.Test && attempt is not null && attempt.SelectedQuestionIds().Count > 0)
                        {
                            var sequence = attempt.SelectedQuestionIds();
                            activitySheets = sequence.Select(id => activitySheets.Single(sheet => sheet.Id == id)).ToArray();
                        }
                        var activityResults = sheetResults.Where(result => result.EnrollmentId == enrollment.Id && activitySheets.Any(sheet => sheet.Id == result.CourseSheetId)).ToArray();
                        var answeredQuestions = activity.ActivityType == CourseActivityTypes.Test
                            ? activityResults.Length
                            : activitySheets.Count(sheet => completedSheetIds.Contains(sheet.Id));
                        return new CourseActivityDto(
                            activity.Id, activity.Name, activity.Description, activity.ActivityType, activity.EstimatedMinutes, activity.MaximumQuestions, activity.SortOrder, activity.IsVisible,
                            activitySheets.Select(sheet =>
                            {
                                var homework = homeworkSubmissions.SingleOrDefault(x => x.EnrollmentId == enrollment.Id && x.CourseSheetId == sheet.Id);
                                var attachment = sheet.AttachmentPath is not null && sheet.AttachmentFileName is not null && sheet.AttachmentContentType is not null && sheet.AttachmentSize is { } attachmentSize
                                    ? new CourseMaterialAttachmentDto(sheet.AttachmentFileName, sheet.AttachmentContentType, attachmentSize)
                                    : null;
                                var isCompleted = activity.ActivityType == CourseActivityTypes.Test
                                    ? activityResults.Any(result => result.CourseSheetId == sheet.Id)
                                    : completedSheetIds.Contains(sheet.Id);
                                return new CourseSheetDto(sheet.Id, sheet.Name, sheet.Description, sheet.Text1, sheet.Score, sheet.SortOrder, isCompleted, CourseSheetQuestionTypes.Code(sheet.QuestionType), activity.EstimatedMinutes,
                                    sheetOptions.Where(option => option.CourseSheetId == sheet.Id).Select(option => new CourseSheetOptionDto(option.Id, option.Name, option.Description, false, option.SortOrder)).ToArray(),
                                    attachment, homework is null ? null : StudentHomeworkDto(homework));
                            }).ToArray(),
                            activity.ActivityType == CourseActivityTypes.Test ? attempt?.Status.ToString() ?? CourseActivityAttemptStatus.Pending.ToString() : "NotApplicable", attempt?.StartedAtUtc, attempt?.ExpiresAtUtc, attempt?.FinishedAtUtc,
                            activity.ActivityType == CourseActivityTypes.Test ? answeredQuestions : 0,
                            activity.ActivityType == CourseActivityTypes.Test ? activitySheets.Length : 0,
                            activity.ActivityType == CourseActivityTypes.Test ? activityResults.Sum(x => x.Score) : 0m,
                            activity.ActivityType == CourseActivityTypes.Test ? activitySheets.Sum(x => x.Score) : 0m);
                    }).ToArray())).ToArray(), module.Description)).ToArray()
                : Array.Empty<CourseContentModuleDto>();
            var academy = academies[offering.AcademyId];
            return new StudentEnrollmentDto(enrollment.Id, offering.AcademyId, academy.Name, offering.CourseId, courses[offering.CourseId].Name, offering.Id, offering.Name, offering.StartsAtUtc, offering.EndsAtUtc, enrollment.AvailableSessions, sessionDtos, content, academy.PublicLogoPath, academy.Description, offering.Amount == 0m, offering.ClassroomMode.ToString());
        }).ToArray();
    }

    private sealed record EvaluationAccess(Enrollment Enrollment, CourseActivity Activity);
}
