using Chess.Domain.Common;

namespace Chess.Domain.Training;

public enum RushStatus { Running, Finished }
public enum RushMode { Time, Survival }

public sealed class RushSession
{
    private RushSession() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public Guid? CommandId { get; private set; }
    public BattleRushDifficulty Difficulty { get; private set; }
    public RushMode Mode { get; private set; }
    public int DurationMinutes { get; private set; }
    public int TargetExercises { get; private set; }
    public int MaximumErrors { get; private set; }
    public RushStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset EndsAtUtc { get; private set; }
    public DateTimeOffset? FinishedAtUtc { get; private set; }
    public int CorrectAnswers { get; private set; }
    public int Errors { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static RushSession Start(Guid userId, BattleRushDifficulty difficulty, BattleRushConfiguration configuration, DateTimeOffset now, Guid? commandId = null)
        => Start(userId, difficulty, RushMode.Time, configuration.DurationMinutes, configuration.TargetExercises, configuration.MaximumErrors, now, commandId);

    public static RushSession Start(Guid userId, BattleRushDifficulty difficulty, RushMode mode, int durationMinutes, int targetExercises, int maximumErrors, DateTimeOffset now, Guid? commandId = null)
    {
        if (userId == Guid.Empty || durationMinutes is < 1 or > 60 || targetExercises is < 1 or > 100 || maximumErrors is < 1 or > 100)
            throw new DomainException("rush.invalid_configuration", "Rush configuration is invalid.");
        if (commandId == Guid.Empty) throw new DomainException("rush.invalid_command", "Rush command identifier is invalid.");
        return new RushSession { UserId = userId, CommandId = commandId, Difficulty = difficulty, Mode = mode, DurationMinutes = durationMinutes, TargetExercises = targetExercises, MaximumErrors = maximumErrors, Status = RushStatus.Running, CreatedAtUtc = now, StartedAtUtc = now, EndsAtUtc = mode == RushMode.Time ? now.AddMinutes(durationMinutes) : DateTimeOffset.MaxValue };
    }

    public void Record(bool isCorrect, DateTimeOffset now)
    {
        if (Status != RushStatus.Running) throw new DomainException("rush.not_running", "Rush is not running.");
        if (Mode == RushMode.Time && now >= EndsAtUtc) { Finish(now); throw new DomainException("rush.expired", "Rush duration has elapsed."); }
        if (isCorrect) CorrectAnswers++; else Errors++;
        if (CorrectAnswers >= TargetExercises || Errors >= MaximumErrors) Finish(now);
    }

    public bool FinishIfExpired(DateTimeOffset now) => Mode == RushMode.Time && Status == RushStatus.Running && now >= EndsAtUtc && Finish(now);
    public bool Finish(DateTimeOffset now) { if (Status == RushStatus.Finished) return false; Status = RushStatus.Finished; FinishedAtUtc = now; return true; }
}

public sealed class RushPuzzle
{
    private RushPuzzle() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid RushSessionId { get; private set; }
    public Guid PuzzleId { get; private set; }
    public int SortOrder { get; private set; }
    public static RushPuzzle Create(Guid rushSessionId, Guid puzzleId, int sortOrder) => rushSessionId == Guid.Empty || puzzleId == Guid.Empty || sortOrder < 0 ? throw new DomainException("rush.invalid_puzzle", "Rush puzzle is invalid.") : new RushPuzzle { RushSessionId = rushSessionId, PuzzleId = puzzleId, SortOrder = sortOrder };
}

public sealed class RushAttempt
{
    private RushAttempt() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid RushSessionId { get; private set; }
    public Guid PuzzleId { get; private set; }
    public string Answer { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public static RushAttempt Create(Guid rushSessionId, Guid puzzleId, string? answer, bool correct, DateTimeOffset now) { var normalized = TrainingPuzzleAttempt.Normalize(answer); if (rushSessionId == Guid.Empty || puzzleId == Guid.Empty || normalized.Length is < 1 or > 2000) throw new DomainException("rush.invalid_attempt", "Rush attempt is invalid."); return new RushAttempt { RushSessionId = rushSessionId, PuzzleId = puzzleId, Answer = normalized, IsCorrect = correct, SubmittedAtUtc = now }; }
}
