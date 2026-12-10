[CmdletBinding()]
param([Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$ArtifactPath)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$artifact = [IO.Path]::GetFullPath($ArtifactPath)
$manifestPath = Join-Path $artifact 'release-manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) { throw 'release-manifest.json is missing.' }
$manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json

if ($manifest.SchemaVersion -ne 1 -or $manifest.Configuration -ne 'Release') { throw 'Unsupported release manifest.' }
if ($manifest.Security.SecretsIncluded -ne $false -or $manifest.Security.LegacyAccess -ne 'not-accessed') { throw 'Unsafe release manifest.' }
if ($manifest.Commit -notmatch '^[0-9a-f]{7,40}$') { throw 'Invalid release commit.' }
if (@($manifest.Migrations).Count -eq 0 -or [string]::IsNullOrWhiteSpace($manifest.LatestModelMigration)) { throw 'Migration traceability is missing.' }

foreach ($required in @('Chess.Api.dll', 'wwwroot/index.html', 'appsettings.json')) {
    if (-not (Test-Path -LiteralPath (Join-Path $artifact ($required -replace '/', [IO.Path]::DirectorySeparatorChar)) -PathType Leaf)) {
        throw "Required release file is missing: $required"
    }
}

foreach ($entry in @($manifest.Files)) {
    $path = Join-Path $artifact ($entry.Path -replace '/', [IO.Path]::DirectorySeparatorChar)
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Manifest file is missing: $($entry.Path)" }
    if ((Get-Item -LiteralPath $path).Length -ne $entry.Bytes) { throw "File length mismatch: $($entry.Path)" }
    if ((Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash -ne $entry.Sha256) { throw "File hash mismatch: $($entry.Path)" }
}

$settings = Get-Content -Raw -LiteralPath (Join-Path $artifact 'appsettings.json') | ConvertFrom-Json
if ($null -ne $settings.PSObject.Properties['ConnectionStrings']) { throw 'Connection strings must not be published.' }
if ($settings.Build.Commit -ne $manifest.Commit -or $settings.Build.Version -ne $manifest.Version) { throw 'Build metadata and manifest differ.' }

[pscustomobject][ordered]@{
    Result = 'passed'
    Version = $manifest.Version
    Commit = $manifest.Commit
    FilesVerified = @($manifest.Files).Count
    MigrationsRecorded = @($manifest.Migrations).Count
    LatestModelMigration = $manifest.LatestModelMigration
} | ConvertTo-Json
