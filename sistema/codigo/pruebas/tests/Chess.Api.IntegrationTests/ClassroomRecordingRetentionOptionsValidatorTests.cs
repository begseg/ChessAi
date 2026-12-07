using Chess.Infrastructure.Persistence;

namespace Chess.Api.IntegrationTests;

public sealed class ClassroomRecordingRetentionOptionsValidatorTests
{
    private readonly ClassroomRecordingRetentionOptionsValidator validator = new();

    [Fact]
    public void Validate_AcceptsTheDocumentedPolicy()
    {
        var result = validator.Validate(null, new ClassroomRecordingRetentionOptions
        {
            RetentionDays = 30,
            CleanupIntervalHours = 12
        });

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData(0, 12)]
    [InlineData(3651, 12)]
    [InlineData(30, 0)]
    [InlineData(30, 169)]
    public void Validate_RejectsUnsafeRetentionOrCleanupIntervals(int retentionDays, int cleanupIntervalHours)
    {
        var result = validator.Validate(null, new ClassroomRecordingRetentionOptions
        {
            RetentionDays = retentionDays,
            CleanupIntervalHours = cleanupIntervalHours
        });

        Assert.True(result.Failed);
    }
}
