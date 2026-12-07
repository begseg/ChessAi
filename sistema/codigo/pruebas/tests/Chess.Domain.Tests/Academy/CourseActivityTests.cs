using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class CourseActivityTests
{
    [Theory]
    [InlineData("board")]
    [InlineData("video")]
    [InlineData("lesson")]
    [InlineData("test")]
    [InlineData("resource")]
    [InlineData("homework")]
    [InlineData("forum")]
    public void Create_AcceptsEveryLegacyActivityType(string activityType)
    {
        var activity = CourseActivity.Create(Guid.NewGuid(), "Actividad", null, activityType.ToUpperInvariant(), 15, null, 1);

        Assert.Equal(activityType, activity.ActivityType);
    }

    [Fact]
    public void Create_RejectsTypesOutsideTheLegacyCatalog()
    {
        var error = Assert.Throws<DomainException>(() =>
            CourseActivity.Create(Guid.NewGuid(), "Actividad", null, "Puzzle", 15, null, 1));

        Assert.Equal("course_activity.invalid_type", error.Code);
    }

    [Fact]
    public void Visibility_CanFollowTheLegacyInternalAndPublicCycle()
    {
        var activity = CourseActivity.Create(Guid.NewGuid(), "Actividad", null, "lesson", 15, null, 1);

        Assert.True(activity.IsVisible);

        activity.SetVisibility(false);
        Assert.False(activity.IsVisible);

        activity.SetVisibility(true);
        Assert.True(activity.IsVisible);
    }

    [Fact]
    public void BoardPgn_NormalizesAValidUploadedGame()
    {
        var pgn = CourseActivityTypes.NormalizeBoardPgn("  [Event \"Clase\"]\n\n1. e4 e5 2. Nf3  ");

        Assert.Equal("[Event \"Clase\"]\n\n1. e4 e5 2. Nf3", pgn);
    }

    [Fact]
    public void BoardPgn_RejectsContentWithoutPgnMovesOrFen()
    {
        var error = Assert.Throws<DomainException>(() => CourseActivityTypes.NormalizeBoardPgn("contenido sin partida"));

        Assert.Equal("course_activity.invalid_board_pgn", error.Code);
    }
}

public sealed class CourseSheetTests
{
    [Theory]
    [InlineData("UnaOpcion", CourseSheetQuestionTypes.SingleChoice)]
    [InlineData("SeleccionMultiple", CourseSheetQuestionTypes.MultipleChoice)]
    public void LegacyQuestionTypesAreClosedAndRoundTrip(string code, int value)
    {
        Assert.Equal(value, CourseSheetQuestionTypes.Parse(code));
        Assert.Equal(code, CourseSheetQuestionTypes.Code(value));
    }

    [Fact]
    public void UnsupportedQuestionTypeIsRejected()
    {
        var error = Assert.Throws<DomainException>(() => CourseSheetQuestionTypes.Parse("TextoLibre"));
        Assert.Equal("course_sheet.invalid_question_type", error.Code);
    }

    [Fact]
    public void SheetAndOptionsPreserveLegacyScoreValidityAndOrder()
    {
        var sheet = CourseSheet.Create(Guid.NewGuid(), "Pregunta", "Descripción", "¿Cuál es correcta?", 12.5m, 2, CourseSheetQuestionTypes.MultipleChoice);
        var option = CourseSheetOption.Create(sheet.Id, "Opción A", null, true, 1);

        Assert.Equal(12.5m, sheet.Score);
        Assert.Equal(CourseSheetQuestionTypes.MultipleChoice, sheet.QuestionType);
        Assert.True(option.IsCorrect);
        Assert.Equal(1, option.SortOrder);
    }

    [Fact]
    public void HomeworkMaterial_PreservesPrivateFileMetadata()
    {
        var sheet = CourseSheet.Create(Guid.NewGuid(), "Tarea", null, "Entrega el análisis", 20m, 1);

        sheet.SetAttachment("materials/key/file.pdf", "instrucciones.pdf", "application/pdf", 512);

        Assert.Equal("materials/key/file.pdf", sheet.AttachmentPath);
        Assert.Equal("instrucciones.pdf", sheet.AttachmentFileName);
        Assert.Equal("application/pdf", sheet.AttachmentContentType);
        Assert.Equal(512, sheet.AttachmentSize);
    }
}

public sealed class CourseHomeworkSubmissionTests
{
    [Fact]
    public void SubmitAndReview_PreserveTheLegacyDeliveryLifecycle()
    {
        var submittedAt = new DateTimeOffset(2026, 11, 21, 12, 0, 0, TimeSpan.Zero);
        var reviewer = Guid.NewGuid();
        var submission = CourseHomeworkSubmission.Submit(Guid.NewGuid(), Guid.NewGuid(), "submissions/key/file.txt", "tarea.txt", "text/plain", 128, submittedAt);

        Assert.Equal(CourseHomeworkSubmissionStatus.Submitted, submission.Status);
        Assert.Equal(submittedAt, submission.SubmittedAtUtc);
        Assert.Null(submission.ReviewedAtUtc);

        submission.Review(reviewer, 18m, "Buen análisis", submittedAt.AddHours(1));

        Assert.Equal(CourseHomeworkSubmissionStatus.Reviewed, submission.Status);
        Assert.Equal(reviewer, submission.ReviewedByUserId);
        Assert.Equal(18m, submission.Score);
        Assert.Equal("Buen análisis", submission.Feedback);
        Assert.Equal(submittedAt.AddHours(1), submission.ReviewedAtUtc);
    }
}

public sealed class CourseActivityAttemptTests
{
    [Fact]
    public void StartAndFinish_PreserveTheLegacyPerEnrollmentLifecycle()
    {
        var startedAt = new DateTimeOffset(2026, 11, 21, 10, 0, 0, TimeSpan.Zero);
        var attempt = CourseActivityAttempt.Start(Guid.NewGuid(), Guid.NewGuid(), startedAt, 10);

        Assert.Equal(CourseActivityAttemptStatus.InProgress, attempt.Status);
        Assert.Equal(startedAt, attempt.StartedAtUtc);
        Assert.Equal(startedAt.AddMinutes(10), attempt.ExpiresAtUtc);
        Assert.Null(attempt.FinishedAtUtc);

        attempt.Finish(startedAt.AddMinutes(5));

        Assert.Equal(CourseActivityAttemptStatus.Finished, attempt.Status);
        Assert.Equal(startedAt.AddMinutes(5), attempt.FinishedAtUtc);
    }

    [Fact]
    public void Finish_IsIdempotentAndCannotMoveTheOriginalClosure()
    {
        var startedAt = new DateTimeOffset(2026, 11, 21, 10, 0, 0, TimeSpan.Zero);
        var attempt = CourseActivityAttempt.Start(Guid.NewGuid(), Guid.NewGuid(), startedAt, 10);
        attempt.Finish(startedAt.AddMinutes(5));

        attempt.Finish(startedAt.AddMinutes(7));

        Assert.Equal(startedAt.AddMinutes(5), attempt.FinishedAtUtc);
    }

    [Fact]
    public void Deadline_IsAbsoluteAndExpirationClosesAtTheConfiguredInstant()
    {
        var startedAt = new DateTimeOffset(2026, 11, 21, 10, 0, 0, TimeSpan.Zero);
        var attempt = CourseActivityAttempt.Start(Guid.NewGuid(), Guid.NewGuid(), startedAt, 3);

        Assert.False(attempt.HasExpired(startedAt.AddMinutes(2).AddSeconds(59)));
        Assert.True(attempt.HasExpired(startedAt.AddMinutes(3)));

        attempt.Finish(startedAt.AddMinutes(8));

        Assert.Equal(CourseActivityAttemptStatus.Finished, attempt.Status);
        Assert.Equal(startedAt.AddMinutes(3), attempt.FinishedAtUtc);
    }

    [Fact]
    public void UntimedEvaluation_DoesNotInventADeadline()
    {
        var startedAt = new DateTimeOffset(2026, 11, 21, 10, 0, 0, TimeSpan.Zero);
        var attempt = CourseActivityAttempt.Start(Guid.NewGuid(), Guid.NewGuid(), startedAt, 0);

        Assert.Null(attempt.ExpiresAtUtc);
        Assert.False(attempt.HasExpired(startedAt.AddYears(1)));
    }

    [Fact]
    public void Start_PersistsTheExactLegacyStyleQuestionSequence()
    {
        var questions = new[] { Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid() };

        var attempt = CourseActivityAttempt.Start(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, 15, questions);

        Assert.Equal(questions, attempt.SelectedQuestionIds());
        Assert.Equal(string.Join(',', questions.Select(x => x.ToString("D"))), attempt.QuestionSequence);
    }

    [Fact]
    public void Start_RejectsDuplicatedQuestionsInThePersistedSequence()
    {
        var question = Guid.NewGuid();

        var exception = Assert.Throws<Chess.Domain.Common.DomainException>(() =>
            CourseActivityAttempt.Start(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UtcNow, 15, [question, question]));

        Assert.Equal("course_activity_attempt.invalid_sequence", exception.Code);
    }
}
