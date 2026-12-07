namespace Chess.Infrastructure.Persistence;

/// <summary>
/// Immutable operational evidence for a verified deployment in one database environment.
/// This is separate from EF's schema migration history: it records the release artifact
/// only after its database migration and HTTP verification have completed.
/// </summary>
public sealed class DatabaseDeploymentHistory
{
    public long Id { get; private set; }
    public string EnvironmentName { get; private set; } = string.Empty;
    public string DeploymentId { get; private set; } = string.Empty;
    public string ArtifactSha256 { get; private set; } = string.Empty;
    public int ManifestSchemaVersion { get; private set; }
    public int AppliedMigrationCount { get; private set; }
    public DateTime PublishedAtUtc { get; private set; }
    public DateTime VerifiedAtUtc { get; private set; }
    public string VerificationStatus { get; private set; } = string.Empty;
    public string VerificationEvidence { get; private set; } = string.Empty;
}
