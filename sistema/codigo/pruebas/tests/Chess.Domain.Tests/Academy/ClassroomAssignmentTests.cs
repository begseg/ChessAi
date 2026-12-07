using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class ClassroomAssignmentTests
{
    [Fact]
    public void Progress_AppliesMoveAndAdvancesRevision()
    {
        var now = DateTimeOffset.UtcNow;
        var progress = ClassroomAssignmentProgress.Start(Guid.NewGuid(), Guid.NewGuid(), "initial-fen", now);

        progress.ApplyMove(0, "after-e4", "e2e4", now.AddSeconds(1));

        Assert.Equal(1, progress.Revision);
        Assert.Equal("after-e4", progress.CurrentFen);
        Assert.Equal("e2e4", progress.Moves);
    }

    [Fact]
    public void Progress_RejectsStaleRevision()
    {
        var progress = ClassroomAssignmentProgress.Start(Guid.NewGuid(), Guid.NewGuid(), "initial-fen", DateTimeOffset.UtcNow);
        progress.ApplyMove(0, "after-e4", "e2e4", DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => progress.ApplyMove(0, "after-e5", "e2e4 e7e5", DateTimeOffset.UtcNow));

        Assert.Equal("assignment_progress.conflict", error.Code);
    }

    [Fact]
    public void Create_ValidAssignment_PreservesTerms()
    {
        var due = DateTimeOffset.UtcNow.AddDays(1);
        var assignment = ClassroomAssignment.Create(Guid.NewGuid(), Guid.NewGuid(), due, 3);
        Assert.Equal(due, assignment.DueAtUtc);
        Assert.Equal(3, assignment.MaximumAttempts);
    }

    [Fact]
    public void Create_TimedAssignment_UsesOneSynchronizedWindow()
    {
        var startsAt = new DateTimeOffset(2026, 11, 21, 15, 0, 2, TimeSpan.Zero);

        var assignment = ClassroomAssignment.Create(
            Guid.NewGuid(), Guid.NewGuid(), null, 3,
            durationMinutes: 3, startsAtUtc: startsAt);

        Assert.Equal(startsAt, assignment.StartsAtUtc);
        Assert.Equal(startsAt.AddMinutes(3), assignment.DueAtUtc);
        Assert.Equal(3, assignment.DurationMinutes);
        Assert.False(assignment.HasStarted(startsAt.AddMilliseconds(-1)));
        Assert.True(assignment.HasStarted(startsAt));
        Assert.False(assignment.HasExpired(startsAt.AddMinutes(3).AddMilliseconds(-1)));
        Assert.True(assignment.HasExpired(startsAt.AddMinutes(3)));
    }

    [Fact]
    public void Create_TimedAssignmentWithoutStart_Throws()
    {
        var error = Assert.Throws<DomainException>(() => ClassroomAssignment.Create(
            Guid.NewGuid(), Guid.NewGuid(), null, 1, durationMinutes: 3));

        Assert.Equal("assignment.schedule_required", error.Code);
    }

    [Fact]
    public void Create_WithExerciseAndBoardContext_FreezesTheAssignedSnapshot()
    {
        var assignment = ClassroomAssignment.Create(
            Guid.NewGuid(), Guid.NewGuid(), null, 2, 50m, 5m, "Resuelve la posición",
            "EX-17", "Mate en dos", "Busca una desviación", "e2e4", "h5f7", "e2e4 e7e5 d1h5",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1", "1. e4 e5 *",
            "r1bqkbnr/pppp1ppp/2n5/4p3/4P3/5N2/PPPP1PPP/RNBQKB1R w KQkq - 2 3", "1. e4 e5 2. Nf3 Nc6 *", "0/0/0/0", 4);

        Assert.Equal("EX-17", assignment.PuzzleCodeSnapshot);
        Assert.Equal("Mate en dos", assignment.PuzzleNameSnapshot);
        Assert.Equal("e2e4 e7e5 d1h5", assignment.PuzzleSolutionMovesSnapshot);
        Assert.Equal("1. e4 e5 2. Nf3 Nc6 *", assignment.BoardPgnSnapshot);
        Assert.Equal("0/0/0/0", assignment.BoardPgnSelectedPathSnapshot);
        Assert.Equal(4, assignment.BoardRevisionSnapshot);
        Assert.Equal("preloaded", assignment.Source);
    }

    [Fact]
    public void Create_RejectsAnInvalidBoardRevision()
    {
        var error = Assert.Throws<DomainException>(() => ClassroomAssignment.Create(Guid.NewGuid(), Guid.NewGuid(), null, 1, boardRevision: -1));

        Assert.Equal("assignment.invalid", error.Code);
    }

    [Fact]
    public void CreateFromPgn_FreezesARecordedExerciseWithoutCatalogPuzzle()
    {
        var assignment = ClassroomAssignment.CreateFromPgn(
            Guid.NewGuid(), "last", "ej-classroom-1", "Ejercicio grabado",
            "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1",
            "1. e4 e5 *", "e2e4 e7e5", null, 2,
            boardFen: "8/8/8/8/8/8/8/K6k w - - 0 1",
            boardPgn: "1. Ka2 *", boardPgnSelectedPath: "0", boardRevision: 7,
            durationMinutes: 3, startsAtUtc: DateTimeOffset.UtcNow);

        Assert.Null(assignment.PuzzleId);
        Assert.Equal("last", assignment.Source);
        Assert.Equal("1. e4 e5 *", assignment.PuzzlePgnSnapshot);
        Assert.Equal("e2e4 e7e5", assignment.PuzzleSolutionMovesSnapshot);
        Assert.Equal(7, assignment.BoardRevisionSnapshot);
    }

    [Fact]
    public void CreateFromPgn_RejectsAnUnknownSource()
    {
        var error = Assert.Throws<DomainException>(() => ClassroomAssignment.CreateFromPgn(
            Guid.NewGuid(), "external", "code", "name", "fen", "1. e4 *", "e2e4", null, 1));

        Assert.Equal("assignment.recorded_pgn_invalid", error.Code);
    }

    [Fact]
    public void Create_ZeroAttempts_Throws()
    {
        Assert.Throws<DomainException>(() => ClassroomAssignment.Create(Guid.NewGuid(), Guid.NewGuid(), null, 0));
    }

    [Fact]
    public void Attempt_NormalizesAnswerAndPreservesResult()
    {
        var attempt = ClassroomAssignmentAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), 1, " Nf3 ", true, DateTimeOffset.UtcNow);

        Assert.Equal("nf3", attempt.Answer);
        Assert.True(attempt.IsCorrect);
        Assert.Equal(100m, attempt.Score);
        Assert.Equal(1, attempt.AttemptNumber);
    }

    [Fact]
    public void Attempt_BlankAnswer_Throws()
    {
        Assert.Throws<DomainException>(() => ClassroomAssignmentAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), 1, " ", false, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Attempt_IncorrectAnswer_HasZeroScore()
    {
        var attempt = ClassroomAssignmentAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), 1, "e4", false, DateTimeOffset.UtcNow);

        Assert.Equal(0m, attempt.Score);
    }

    [Fact]
    public void Attempt_UsesConfiguredRubricScore()
    {
        var attempt = ClassroomAssignmentAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), 1, "e4", true, DateTimeOffset.UtcNow, 35.5m);

        Assert.Equal(35.5m, attempt.Score);
    }

    [Fact]
    public void RubricCriterion_Create_NormalizesItsPedagogicalTerms()
    {
        var criterion = ClassroomAssignmentRubricCriterion.Create(Guid.NewGuid(), "  Precisión táctica  ", " Identifica la jugada ganadora. ", 60m, 2);

        Assert.Equal("Precisión táctica", criterion.Name);
        Assert.Equal("Identifica la jugada ganadora.", criterion.Description);
        Assert.Equal(60m, criterion.MaximumScore);
        Assert.Equal(2, criterion.SortOrder);
    }

    [Fact]
    public void RubricCriterion_WithoutScore_Throws()
    {
        var error = Assert.Throws<DomainException>(() => ClassroomAssignmentRubricCriterion.Create(Guid.NewGuid(), "Cálculo", null, 0m, 1));

        Assert.Equal("assignment_rubric.invalid", error.Code);
    }

    [Fact]
    public void RubricScore_UpdatesAttemptScoreAndAuditsTeacher()
    {
        var attempt = ClassroomAssignmentAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), 1, "e4", false, DateTimeOffset.UtcNow);
        var teacher = Guid.NewGuid();
        var assessment = ClassroomAssignmentAttemptRubricScore.Create(attempt.Id, Guid.NewGuid(), 25m, "Buen cálculo", teacher, DateTimeOffset.UtcNow);

        attempt.UpdateScore(25m);

        Assert.Equal(25m, attempt.Score);
        Assert.Equal(teacher, assessment.TeacherUserId);
        Assert.Equal("Buen cálculo", assessment.Feedback);
    }

    [Fact]
    public void Attempt_Feedback_IsTrimmedAndAudited()
    {
        var attempt = ClassroomAssignmentAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), 1, "e4", false, DateTimeOffset.UtcNow);
        var teacher = Guid.NewGuid(); var reviewedAt = DateTimeOffset.UtcNow.AddMinutes(1);

        attempt.UpdateTeacherFeedback(" Bien intentado ", teacher, reviewedAt);

        Assert.Equal("Bien intentado", attempt.TeacherFeedback);
        Assert.Equal(teacher, attempt.FeedbackTeacherUserId);
        Assert.Equal(reviewedAt, attempt.FeedbackUpdatedAtUtc);
    }
}
