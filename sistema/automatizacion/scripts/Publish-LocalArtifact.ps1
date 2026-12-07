[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$OutputPath,
    [switch]$UseExistingPublishedOutput,
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$projectRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $projectRoot 'server\Chess.Api\Chess.Api.csproj'
$migrationDirectory = Join-Path $projectRoot 'server\Chess.Infrastructure\Persistence\Migrations'
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)

if (Test-Path -LiteralPath $resolvedOutputPath) {
    $existing = @(Get-ChildItem -LiteralPath $resolvedOutputPath -Force)
    if ($existing.Count -gt 0 -and -not $UseExistingPublishedOutput) {
        throw "The artifact output directory must be empty: $resolvedOutputPath"
    }
}
else {
    if ($UseExistingPublishedOutput) { throw "Existing published output was not found: $resolvedOutputPath" }
    New-Item -ItemType Directory -Path $resolvedOutputPath -Force | Out-Null
}

if (-not $UseExistingPublishedOutput) {
    & dotnet publish $apiProject --configuration $Configuration --no-restore --output $resolvedOutputPath -p:UseAppHost=false
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }
}

$requiredPaths = @('Chess.Api.dll', 'wwwroot\index.html')
foreach ($relativePath in $requiredPaths) {
    if (-not (Test-Path -LiteralPath (Join-Path $resolvedOutputPath $relativePath) -PathType Leaf)) {
        throw "The published artifact is missing required file: $relativePath"
    }
}

$files = @(Get-ChildItem -LiteralPath $resolvedOutputPath -Recurse -File |
    Where-Object { $_.Name -ne 'artifact-manifest.json' } |
    Sort-Object FullName |
    ForEach-Object {
        [pscustomobject][ordered]@{
            path = $_.FullName.Substring($resolvedOutputPath.Length).TrimStart('\', '/') -replace '\\', '/'
            bytes = $_.Length
            sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
        }
    })

$migrations = @(Get-ChildItem -LiteralPath $migrationDirectory -Filter '*.cs' -File |
    Where-Object { $_.Name -notlike '*.Designer.cs' -and $_.Name -ne 'ChessDbContextModelSnapshot.cs' } |
    Sort-Object Name |
    ForEach-Object { [System.IO.Path]::GetFileNameWithoutExtension($_.Name) })

$manifest = [pscustomobject][ordered]@{
    schemaVersion = 1
    generatedAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
    scope = 'local-artifact-only'
    configuration = $Configuration
    source = [pscustomobject][ordered]@{
        apiProject = 'server/Chess.Api/Chess.Api.csproj'
        migrations = $migrations
    }
    files = $files
    security = [pscustomobject][ordered]@{
        userSecretsIncluded = $false
        legacyAccess = 'not accessed'
        deploymentAuthorized = $false
    }
}

$manifestPath = Join-Path $resolvedOutputPath 'artifact-manifest.json'
$manifest | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $manifestPath -Encoding utf8NoBOM
Write-Output "Local artifact created: $resolvedOutputPath"
Write-Output "Manifest: $manifestPath"
