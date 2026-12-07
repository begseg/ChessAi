using Chess.Domain.Common;

namespace Chess.Domain.Training;

public enum BattleRushStatus { Pending, Running, Finished, Cancelled }
public enum BattleRushOrigin { Friend, Random }
public enum BattleRushDifficulty { Easy, Normal, Hard }

public sealed class BattleRushConfiguration
{
    private BattleRushConfiguration() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public int DurationMinutes { get; private set; }
    public int TargetExercises { get; private set; }
    public int MaximumErrors { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Revision { get; private set; }

    public static BattleRushConfiguration Create(int durationMinutes, int targetExercises, int maximumErrors, DateTimeOffset now) =>
        new BattleRushConfiguration().Update(durationMinutes, targetExercises, maximumErrors, true, now);

    public static BattleRushConfiguration CreateForAvailableExercises(
        int? durationMinutes,
        int? targetExercises,
        int? maximumErrors,
        int availableExercises,
        DateTimeOffset now)
    {
        if (availableExercises <= 0)
            throw new DomainException("battle_rush.insufficient_puzzles", "There are no new Battle Rush puzzles available for both players.");
        return Create(
            durationMinutes ?? 5,
            Math.Min(targetExercises ?? 30, availableExercises),
            maximumErrors ?? 3,
            now);
    }

    public BattleRushConfiguration Update(int durationMinutes, int targetExercises, int maximumErrors, bool isActive, DateTimeOffset now)
    {
        if (durationMinutes is < 1 or > 60 || targetExercises is < 1 or > 100 || maximumErrors is < 1 or > 100)
            throw new DomainException("battle_rush.invalid_configuration", "Battle Rush configuration is invalid.");
        DurationMinutes = durationMinutes;
        TargetExercises = targetExercises;
        MaximumErrors = maximumErrors;
        IsActive = isActive;
        if (CreatedAtUtc == default) CreatedAtUtc = now;
        else Revision++;
        UpdatedAtUtc = now;
        return this;
    }
}

public sealed class BattleRush
{
    private BattleRush() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ChallengerUserId { get; private set; }
    public Guid OpponentUserId { get; private set; }
    public Guid? CommandId { get; private set; }
    public BattleRushDifficulty Difficulty { get; private set; }
    public BattleRushOrigin Origin { get; private set; }
    public int DurationMinutes { get; private set; }
    public int TargetExercises { get; private set; }
    public int MaximumErrors { get; private set; }
    public BattleRushStatus Status { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? EndsAtUtc { get; private set; }
    public DateTimeOffset? FinishedAtUtc { get; private set; }
    public Guid? WinnerUserId { get; private set; }
    public int ChallengerCorrectAnswers { get; private set; }
    public int OpponentCorrectAnswers { get; private set; }
    public int ChallengerErrors { get; private set; }
    public int OpponentErrors { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static BattleRush Create(Guid challengerUserId, Guid opponentUserId, BattleRushDifficulty difficulty, BattleRushOrigin origin, BattleRushConfiguration configuration, DateTimeOffset now, Guid? commandId = null)
    {
        if (challengerUserId == Guid.Empty || opponentUserId == Guid.Empty || challengerUserId == opponentUserId)
            throw new DomainException("battle_rush.invalid_players", "Battle Rush requires two different players.");
        if (!configuration.IsActive)
            throw new DomainException("battle_rush.configuration_inactive", "Battle Rush is not currently available.");
        if (commandId == Guid.Empty)
            throw new DomainException("battle_rush.invalid_command", "The Battle Rush command identifier is invalid.");
        return new BattleRush
        {
            ChallengerUserId = challengerUserId,
            OpponentUserId = opponentUserId,
            CommandId = commandId,
            Difficulty = difficulty,
            Origin = origin,
            DurationMinutes = configuration.DurationMinutes,
            TargetExercises = configuration.TargetExercises,
            MaximumErrors = configuration.MaximumErrors,
            Status = BattleRushStatus.Pending,
            CreatedAtUtc = now
        };
    }

    public void Start(Guid actorUserId, DateTimeOffset now)
    {
        if (actorUserId != OpponentUserId)
            throw new DomainException("battle_rush.acceptance_required", "Only the challenged player may accept a battle.");
        if (Status != BattleRushStatus.Pending)
            throw new DomainException("battle_rush.cannot_start", "Only a pending battle can be started.");
        Status = BattleRushStatus.Running;
        StartedAtUtc = now;
        EndsAtUtc = now.AddMinutes(DurationMinutes);
    }

    public void RecordAnswer(Guid actorUserId, bool isCorrect, DateTimeOffset now)
    {
        RequireParticipant(actorUserId);
        if (Status != BattleRushStatus.Running)
            throw new DomainException("battle_rush.not_running", "The battle is not running.");
        if (StartedAtUtc is not null && now < StartedAtUtc)
            throw new DomainException("battle_rush.not_started", "The synchronized Battle Rush countdown has not finished.");
        if (EndsAtUtc is not null && now >= EndsAtUtc)
        {
            Finish(now);
            throw new DomainException("battle_rush.expired", "The battle duration has elapsed.");
        }
        if (actorUserId == ChallengerUserId)
        {
            if (ChallengerErrors >= MaximumErrors) throw new DomainException("battle_rush.error_limit_reached", "The challenger reached the error limit.");
            if (isCorrect) ChallengerCorrectAnswers++; else ChallengerErrors++;
            if (ChallengerCorrectAnswers >= TargetExercises || ChallengerErrors >= MaximumErrors) Finish(now);
        }
        else
        {
            if (OpponentErrors >= MaximumErrors) throw new DomainException("battle_rush.error_limit_reached", "The opponent reached the error limit.");
            if (isCorrect) OpponentCorrectAnswers++; else OpponentErrors++;
            if (OpponentCorrectAnswers >= TargetExercises || OpponentErrors >= MaximumErrors) Finish(now);
        }
    }

    public bool FinishIfExpired(DateTimeOffset now) =>
        Status == BattleRushStatus.Running && EndsAtUtc is not null && now >= EndsAtUtc && Finish(now);

    public bool Finish(DateTimeOffset now)
    {
        if (Status == BattleRushStatus.Finished) return false;
        if (Status != BattleRushStatus.Running)
            throw new DomainException("battle_rush.cannot_finish", "Only a running battle can be finished.");
        Status = BattleRushStatus.Finished;
        FinishedAtUtc = now;
        WinnerUserId = CompareScores() switch
        {
            > 0 => ChallengerUserId,
            < 0 => OpponentUserId,
            _ => null
        };
        return true;
    }

    public void Cancel(Guid actorUserId, DateTimeOffset now)
    {
        RequireParticipant(actorUserId);
        if (Status != BattleRushStatus.Pending)
            throw new DomainException("battle_rush.cannot_cancel", "Only a pending battle can be cancelled.");
        Status = BattleRushStatus.Cancelled;
        FinishedAtUtc = now;
    }

    public void CancelAdministratively(DateTimeOffset now)
    {
        if (Status == BattleRushStatus.Cancelled) return;
        if (Status == BattleRushStatus.Finished)
            throw new DomainException("battle_rush.cannot_cancel", "A finished battle cannot be cancelled.");
        Status = BattleRushStatus.Cancelled;
        FinishedAtUtc = now;
    }

    private int CompareScores()
    {
        var correct = ChallengerCorrectAnswers.CompareTo(OpponentCorrectAnswers);
        return correct != 0 ? correct : OpponentErrors.CompareTo(ChallengerErrors);
    }

    private void RequireParticipant(Guid actorUserId)
    {
        if (actorUserId != ChallengerUserId && actorUserId != OpponentUserId)
            throw new DomainException("battle_rush.access_denied", "Only a battle participant may perform this action.");
    }
}

public sealed class BattleRushPuzzle
{
    private BattleRushPuzzle() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid BattleRushId { get; private set; }
    public Guid PuzzleId { get; private set; }
    public int SortOrder { get; private set; }

    public static BattleRushPuzzle Create(Guid battleRushId, Guid puzzleId, int sortOrder)
    {
        if (battleRushId == Guid.Empty || puzzleId == Guid.Empty || sortOrder < 0)
            throw new DomainException("battle_rush.invalid_puzzle", "The battle puzzle is invalid.");
        return new BattleRushPuzzle { BattleRushId = battleRushId, PuzzleId = puzzleId, SortOrder = sortOrder };
    }
}

public sealed class BattleRushAttempt
{
    private BattleRushAttempt() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid BattleRushId { get; private set; }
    public Guid PuzzleId { get; private set; }
    public Guid UserId { get; private set; }
    public string Answer { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }

    public static BattleRushAttempt Create(Guid battleRushId, Guid puzzleId, Guid userId, string? answer, bool isCorrect, DateTimeOffset submittedAtUtc)
    {
        var normalized = TrainingPuzzleAttempt.Normalize(answer);
        if (battleRushId == Guid.Empty || puzzleId == Guid.Empty || userId == Guid.Empty || normalized.Length is < 1 or > 2000)
            throw new DomainException("battle_rush.invalid_attempt", "The battle attempt is invalid.");
        return new BattleRushAttempt { BattleRushId = battleRushId, PuzzleId = puzzleId, UserId = userId, Answer = normalized, IsCorrect = isCorrect, SubmittedAtUtc = submittedAtUtc };
    }
}
