using Chess.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Integrations;

public sealed class FeatureFlagOptions
{
    public const string SectionName = "FeatureFlags";

    public Dictionary<string, FeatureFlagDefinition> Flags { get; init; } = new(StringComparer.Ordinal);
}

public sealed class FeatureFlagDefinition
{
    public bool Enabled { get; init; }
    public HashSet<Guid> AllowedUserIds { get; init; } = [];
}

public sealed class ConfigurationFeatureFlagService(IOptionsMonitor<FeatureFlagOptions> options) : IFeatureFlagService
{
    public bool IsEnabled(string flagName, Guid? userId = null)
    {
        if (!FeatureFlagNames.All.Contains(flagName, StringComparer.Ordinal))
            return false;

        if (!options.CurrentValue.Flags.TryGetValue(flagName, out var definition))
            return false;

        return definition.Enabled || (userId.HasValue && definition.AllowedUserIds.Contains(userId.Value));
    }

    public IReadOnlyDictionary<string, bool> EvaluateKnownFlags(Guid? userId = null) =>
        FeatureFlagNames.All.ToDictionary(flag => flag, flag => IsEnabled(flag, userId), StringComparer.Ordinal);
}
