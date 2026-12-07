[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$ArtifactPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$resolvedArtifactPath = [System.IO.Path]::GetFullPath($ArtifactPath)
$manifestPath = Join-Path $resolvedArtifactPath 'artifact-manifest.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) { throw "Artifact manifest is missing: $manifestPath" }

$manifest = Get-Content -Raw -LiteralPath $manifestPath | ConvertFrom-Json
if ($manifest.schemaVersion -ne 1 -or $manifest.scope -ne 'local-artifact-only') { throw 'Artifact manifest has an unsupported schema or scope.' }
if ($manifest.security.userSecretsIncluded -ne $false -or $manifest.security.legacyAccess -ne 'not accessed' -or $manifest.security.deploymentAuthorized -ne $false) {
    throw 'Artifact manifest makes an unsafe security or deployment claim.'
}

if ($manifest.configuration -ne 'Release') { throw 'El artefacto de entrega local debe generarse en configuración Release.' }

$requiredPaths = @('Chess.Api.dll', 'wwwroot/index.html')
foreach ($relativePath in $requiredPaths) {
    $platformPath = Join-Path $resolvedArtifactPath ($relativePath -replace '/', [System.IO.Path]::DirectorySeparatorChar)
    if (-not (Test-Path -LiteralPath $platformPath -PathType Leaf)) { throw "Artifact is missing required file: $relativePath" }
}

if ($manifest.files.Count -eq 0) { throw 'Artifact manifest contains no files.' }
foreach ($entry in $manifest.files) {
    if ([string]::IsNullOrWhiteSpace($entry.path) -or [string]::IsNullOrWhiteSpace($entry.sha256) -or $entry.bytes -lt 0) { throw 'Artifact manifest contains an invalid file entry.' }
    $platformPath = Join-Path $resolvedArtifactPath ($entry.path -replace '/', [System.IO.Path]::DirectorySeparatorChar)
    if (-not (Test-Path -LiteralPath $platformPath -PathType Leaf)) { throw "Manifest file is missing: $($entry.path)" }
    $actual = Get-FileHash -LiteralPath $platformPath -Algorithm SHA256
    if ($actual.Hash -ne $entry.sha256) { throw "Artifact hash mismatch: $($entry.path)" }
    if ((Get-Item -LiteralPath $platformPath).Length -ne $entry.bytes) { throw "Artifact length mismatch: $($entry.path)" }
}

$configurationFiles = @(Get-ChildItem -LiteralPath $resolvedArtifactPath -Filter 'appsettings*.json' -File)
foreach ($configurationFile in $configurationFiles) {
    $configuration = Get-Content -Raw -LiteralPath $configurationFile.FullName | ConvertFrom-Json
    $connectionStringsProperty = $configuration.PSObject.Properties['ConnectionStrings']
    if ($null -ne $connectionStringsProperty -and $null -ne $connectionStringsProperty.Value -and $connectionStringsProperty.Value.PSObject.Properties.Count -gt 0) {
        throw "Artifact configuration must not contain connection strings: $($configurationFile.Name)"
    }
}

[pscustomobject][ordered]@{
    artifactPath = $resolvedArtifactPath
    filesVerified = $manifest.files.Count
    migrationsRecorded = $manifest.source.migrations.Count
    legacyAccess = $manifest.security.legacyAccess
    deploymentAuthorized = $manifest.security.deploymentAuthorized
    result = 'passed'
} | ConvertTo-Json -Depth 4
