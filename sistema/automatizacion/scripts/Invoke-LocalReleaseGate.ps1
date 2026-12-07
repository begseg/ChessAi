[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$ArtifactPath,
    [ValidatePattern('^https?://')]
    [string]$ApiBaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$projectRoot = [System.IO.Path]::GetFullPath((Split-Path -Parent $PSScriptRoot))
$resolvedArtifactPath = [System.IO.Path]::GetFullPath($ArtifactPath)
$legacyRoot = [System.IO.Path]::GetFullPath('D:\EVOLVER\chess.desa.evolverapps.com')

if ($resolvedArtifactPath.TrimEnd('\') -eq $projectRoot.TrimEnd('\')) { throw 'El directorio de artefacto no puede ser la raíz del repositorio.' }
if ($resolvedArtifactPath.StartsWith($legacyRoot, [System.StringComparison]::OrdinalIgnoreCase)) { throw 'La compuerta local no puede escribir en legacy.' }
if (Test-Path -LiteralPath $resolvedArtifactPath) {
    $existing = @(Get-ChildItem -LiteralPath $resolvedArtifactPath -Force)
    if ($existing.Count -gt 0) { throw 'El directorio de artefacto debe estar vacío.' }
}

$publishScript = Join-Path $PSScriptRoot 'Publish-LocalArtifact.ps1'
$verifyScript = Join-Path $PSScriptRoot 'Test-LocalArtifact.ps1'
$preflightScript = Join-Path $PSScriptRoot 'test-local-operational-preflight.ps1'
foreach ($script in @($publishScript, $verifyScript, $preflightScript)) {
    if (-not (Test-Path -LiteralPath $script -PathType Leaf)) { throw "Falta la compuerta requerida: $script" }
}

& $publishScript -OutputPath $resolvedArtifactPath -Configuration Release
& $verifyScript -ArtifactPath $resolvedArtifactPath

$preflightPath = Join-Path $resolvedArtifactPath 'local-preflight.json'
& $preflightScript -ApiBaseUrl $ApiBaseUrl -OutputPath $preflightPath
if ($LASTEXITCODE -ne 0) { throw 'El preflight local no superó los requisitos obligatorios.' }

$preflight = Get-Content -Raw -LiteralPath $preflightPath | ConvertFrom-Json
if (-not $preflight.requiredChecksPassed -or $preflight.legacyAccess -ne 'not accessed') {
    throw 'El preflight no cumple el alcance seguro de publicación local.'
}

[pscustomobject][ordered]@{
    scope = 'local-release-gate-only'
    artifactPath = $resolvedArtifactPath
    artifactManifest = (Join-Path $resolvedArtifactPath 'artifact-manifest.json')
    preflightReport = $preflightPath
    apiBaseUrl = $ApiBaseUrl
    published = $false
    migrationsApplied = $false
    legacyAccess = 'not accessed'
    result = 'passed'
} | ConvertTo-Json -Depth 4
