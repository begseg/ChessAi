[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^https://')][string]$BaseUrl,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{7,40}$')][string]$ExpectedCommit
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$base = $BaseUrl.TrimEnd('/')
$health = Invoke-WebRequest -UseBasicParsing -TimeoutSec 20 -Uri "$base/health/ready"
if ($health.StatusCode -ne 200 -or $health.Content.Trim() -ne 'Healthy') { throw 'Deployment readiness check failed.' }

$version = Invoke-RestMethod -TimeoutSec 20 -Uri "$base/api/v1/version"
if (-not $version.commit.StartsWith($ExpectedCommit, [StringComparison]::OrdinalIgnoreCase) -and
    -not $ExpectedCommit.StartsWith($version.commit, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Deployed commit '$($version.commit)' does not match '$ExpectedCommit'."
}

[pscustomobject][ordered]@{
    Result = 'passed'
    Url = $base
    Version = $version.version
    Commit = $version.commit
    Environment = $version.environment
    LatestModelMigration = $version.latestModelMigration
    Health = 'Healthy'
} | ConvertTo-Json
