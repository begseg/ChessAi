using Chess.Domain.Common;
using Chess.Domain.Training;

namespace Chess.Domain.Tests.Training;

public sealed class TrainingPuzzleAttemptTests
{
    [Fact]
    public void Create_NormalizesAnswer()
    {
        var commandId = Guid.NewGuid();
        var attempt = TrainingPuzzleAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), " E2 E4 ", true, DateTimeOffset.UtcNow, commandId);

        Assert.Equal("e2e4", attempt.Answer);
        Assert.True(attempt.IsCorrect);
        Assert.Equal(commandId, attempt.CommandId);
    }

    [Fact]
    public void Create_RejectsEmptyAnswer()
    {
        Assert.Throws<DomainException>(() => TrainingPuzzleAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), " ", false, DateTimeOffset.UtcNow));
        Assert.Throws<DomainException>(() => TrainingPuzzleAttempt.Create(Guid.NewGuid(), Guid.NewGuid(), "e2e4", false, DateTimeOffset.UtcNow, Guid.Empty));
    }
}
