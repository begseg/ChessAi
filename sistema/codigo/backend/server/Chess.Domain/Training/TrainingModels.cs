namespace Chess.Domain.Training;

public sealed class TrainingPuzzleAttempt
{
    private TrainingPuzzleAttempt() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PuzzleId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid? CommandId { get; private set; }
    public string Answer { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }

    public static TrainingPuzzleAttempt Create(Guid puzzleId, Guid userId, string? answer, bool isCorrect, DateTimeOffset submittedAtUtc, Guid? commandId = null)
    {
        var normalized = Normalize(answer);
        if (puzzleId == Guid.Empty || userId == Guid.Empty || normalized.Length is < 1 or > 2000)
            throw new Common.DomainException("training_attempt.invalid", "The puzzle attempt is invalid.");
        if (commandId == Guid.Empty)
            throw new Common.DomainException("training_attempt.invalid_command", "The puzzle attempt command identifier is invalid.");
        return new TrainingPuzzleAttempt { PuzzleId = puzzleId, UserId = userId, CommandId = commandId, Answer = normalized, IsCorrect = isCorrect, SubmittedAtUtc = submittedAtUtc };
    }

    public static string Normalize(string? value) => new string((value ?? string.Empty).Trim().Where(character => !char.IsWhiteSpace(character)).ToArray()).ToLowerInvariant();
}
