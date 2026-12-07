[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$ArtifactPath,
    [Parameter(Mandatory)][ValidateSet('local', 'dev', 'prod')][string]$EnvironmentName,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$DeploymentId,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$HealthUrl
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$connectionString = $env:CHESSAI_DEPLOY_DB_CONNECTION
if ([string]::IsNullOrWhiteSpace($connectionString)) {
    throw 'Set CHESSAI_DEPLOY_DB_CONNECTION before recording a deployment.'
}

$artifact = [IO.Path]::GetFullPath($ArtifactPath)
$manifestPath = Join-Path $artifact 'artifact-manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) { throw "Artifact manifest is missing: $manifestPath" }
$manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
if ($manifest.schemaVersion -ne 1) { throw 'Unsupported artifact manifest schema.' }

$health = Invoke-WebRequest -Uri $HealthUrl -Method Get -TimeoutSec 30 -SkipHttpErrorCheck
if ($health.StatusCode -ne 200 -or $health.Content.Trim() -ne 'Healthy') { throw "Health verification failed for $HealthUrl." }

$manifestSha256 = (Get-FileHash -LiteralPath $manifestPath -Algorithm SHA256).Hash
$connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
$connection.Open()
try {
    $command = $connection.CreateCommand()
    $command.CommandText = @"
IF OBJECT_ID(N'dbo.DatabaseDeploymentHistory', N'U') IS NULL
    THROW 51000, 'DatabaseDeploymentHistory is not deployed.', 1;

DECLARE @migrationCount int = (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory);
IF NOT EXISTS (SELECT 1 FROM dbo.DatabaseDeploymentHistory WHERE EnvironmentName = @environmentName AND DeploymentId = @deploymentId)
BEGIN
    INSERT dbo.DatabaseDeploymentHistory
        (EnvironmentName, DeploymentId, ArtifactSha256, ManifestSchemaVersion, AppliedMigrationCount, PublishedAtUtc, VerifiedAtUtc, VerificationStatus, VerificationEvidence)
    VALUES
        (@environmentName, @deploymentId, @artifactSha256, @manifestSchemaVersion, @migrationCount, SYSUTCDATETIME(), SYSUTCDATETIME(), N'Passed', @verificationEvidence);
END
"@
    [void]$command.Parameters.AddWithValue('@environmentName', $EnvironmentName)
    [void]$command.Parameters.AddWithValue('@deploymentId', $DeploymentId)
    [void]$command.Parameters.AddWithValue('@artifactSha256', $manifestSha256)
    [void]$command.Parameters.AddWithValue('@manifestSchemaVersion', [int]$manifest.schemaVersion)
    [void]$command.Parameters.AddWithValue('@verificationEvidence', "GET $HealthUrl returned 200 Healthy")
    [void]$command.ExecuteNonQuery()
}
finally { $connection.Dispose() }

[pscustomobject]@{
    environment = $EnvironmentName
    deploymentId = $DeploymentId
    artifactManifestSha256 = $manifestSha256
    healthUrl = $HealthUrl
    result = 'recorded'
} | ConvertTo-Json -Compress
