using Chess.Domain.Common;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Integrations;

public sealed class ClassroomMessageModerationOptions
{
    public const string SectionName = "ClassroomMessageModeration";
    public string[] BlockedTerms { get; init; } = ["phishing", "malware"];
    public int RetentionDays { get; init; } = 30;
}

public sealed class ClassroomMessageModerationOptionsValidator : IValidateOptions<ClassroomMessageModerationOptions>
{
    public ValidateOptionsResult Validate(string? name, ClassroomMessageModerationOptions options) =>
        options.RetentionDays is < 1 or > 3650
            ? ValidateOptionsResult.Fail("Classroom message retention must be between one day and ten years.")
            : ValidateOptionsResult.Success;
}

public sealed class ClassroomMessageModerationPolicy(IOptions<ClassroomMessageModerationOptions> options)
{
    private readonly ClassroomMessageModerationOptions values = options.Value;
    private readonly string[] blockedTerms = options.Value.BlockedTerms.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public void EnsureAllowed(string? body)
    {
        var matched = blockedTerms.FirstOrDefault(term => (body ?? string.Empty).Contains(term, StringComparison.OrdinalIgnoreCase));
        if (matched is not null) throw new DomainException("classroom_message.moderated", "The classroom message contains blocked content.");
    }

    public DateTimeOffset RetainedSince(DateTimeOffset now) => now.AddDays(-values.RetentionDays);
}
