using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Persistence;

public sealed class ClassroomRecordingRetentionOptions
{
    public const string SectionName = "ClassroomRecordingRetention";
    public int RetentionDays { get; init; } = 30;
    public int CleanupIntervalHours { get; init; } = 12;
}

public sealed class ClassroomRecordingRetentionOptionsValidator : IValidateOptions<ClassroomRecordingRetentionOptions>
{
    public ValidateOptionsResult Validate(string? name, ClassroomRecordingRetentionOptions options)
    {
        if (options.RetentionDays is < 1 or > 3650)
            return ValidateOptionsResult.Fail("Classroom recording retention must be between one day and ten years.");
        if (options.CleanupIntervalHours is < 1 or > 168)
            return ValidateOptionsResult.Fail("Classroom recording cleanup interval must be between one hour and seven days.");
        return ValidateOptionsResult.Success;
    }
}
