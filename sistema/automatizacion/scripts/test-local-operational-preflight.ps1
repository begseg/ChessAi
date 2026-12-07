[CmdletBinding()]
param(
    [ValidatePattern('^https?://')]
    [string]$ApiBaseUrl = 'http://localhost:5080',
    [string]$OutputPath = (Join-Path ([System.IO.Path]::GetTempPath()) ("ChessFace-Preflight-{0}.json" -f [Guid]::NewGuid().ToString('N')))
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$apiProject = Join-Path $projectRoot 'server/Chess.Api/Chess.Api.csproj'
$wwwroot = Join-Path $projectRoot 'server/Chess.Api/wwwroot'
$checks = [System.Collections.Generic.List[object]]::new()

function Add-Check([string]$name, [bool]$passed, [string]$detail, [bool]$required = $true) {
    $checks.Add([pscustomobject][ordered]@{
        name = $name
        required = $required
        passed = $passed
        detail = $detail
    })
}

function Invoke-LocalEndpoint([string]$path, [string]$expectedContent = '') {
    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri ("{0}{1}" -f $ApiBaseUrl.TrimEnd('/'), $path) -TimeoutSec 10
        $matches = [string]::IsNullOrWhiteSpace($expectedContent) -or $response.Content -match [regex]::Escape($expectedContent)
        Add-Check "endpoint:$path" ($response.StatusCode -eq 200 -and $matches) "HTTP $($response.StatusCode); contenido esperado: $matches."
    }
    catch {
        Add-Check "endpoint:$path" $false 'No respondió correctamente; inicie el host local y revise el detalle de la excepción local.'
    }
}

try {
    $dotnetVersion = (& dotnet --version 2>$null).Trim()
    Add-Check 'runtime:dotnet' (-not [string]::IsNullOrWhiteSpace($dotnetVersion)) "SDK detectado: $dotnetVersion."
}
catch { Add-Check 'runtime:dotnet' $false 'No se encontró un SDK .NET ejecutable.' }

try {
    $nodeVersion = (& node --version 2>$null).Trim()
    Add-Check 'runtime:node' (-not [string]::IsNullOrWhiteSpace($nodeVersion)) "Node detectado: $nodeVersion."
}
catch { Add-Check 'runtime:node' $false 'No se encontró Node ejecutable.' }

$indexPath = Join-Path $wwwroot 'index.html'
$assetsPath = Join-Path $wwwroot 'assets'
if ((Test-Path -LiteralPath $indexPath -PathType Leaf) -and (Test-Path -LiteralPath $assetsPath -PathType Container)) {
    $assets = @(Get-ChildItem -LiteralPath $assetsPath -File -Include '*.js', '*.css')
    $indexHash = (Get-FileHash -LiteralPath $indexPath -Algorithm SHA256).Hash
    $assetHashes = @($assets | Sort-Object FullName | ForEach-Object { "{0}:{1}" -f $_.Name, (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash })
    $artifactFingerprint = [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData([System.Text.Encoding]::UTF8.GetBytes(($assetHashes -join "`n"))))
    Add-Check 'artifact:spa' ($assets.Count -gt 0) "index SHA-256: $indexHash; JS/CSS assets: $($assets.Count); fingerprint: $artifactFingerprint."
}
else {
    Add-Check 'artifact:spa' $false 'No se encontró el artefacto SPA empaquetado en server/Chess.Api/wwwroot.'
}

$migrationFiles = @(Get-ChildItem -LiteralPath (Join-Path $projectRoot 'server/Chess.Infrastructure/Persistence/Migrations') -Filter '*.cs' -File | Where-Object { $_.Name -notlike '*.Designer.cs' -and $_.Name -ne 'ChessDbContextModelSnapshot.cs' })
Add-Check 'schema:migration-sources' ($migrationFiles.Count -gt 0) "Migraciones EF fuente encontradas: $($migrationFiles.Count)."

try {
    $secretLines = @(& dotnet user-secrets list --project $apiProject 2>$null)
    $hasDatabaseSecret = $secretLines | Where-Object { $_ -match '^ConnectionStrings:ChessDatabase\s*=' } | Select-Object -First 1
    Add-Check 'secrets:local-database-reference' ($null -ne $hasDatabaseSecret) 'Se verificó presencia de la clave local de base de datos sin leer ni imprimir su valor.'
}
catch { Add-Check 'secrets:local-database-reference' $false 'No se pudo verificar la presencia de user-secrets de la API.' }

Invoke-LocalEndpoint '/health/live' 'Healthy'
Invoke-LocalEndpoint '/health/ready' 'Healthy'
Invoke-LocalEndpoint '/openapi/v1.json' 'openapi'
Invoke-LocalEndpoint '/' '<div id="root"></div>'

$backupScript = Join-Path $PSScriptRoot 'test-local-backup-restore.ps1'
Add-Check 'recovery:backup-restore-smoke-available' (Test-Path -LiteralPath $backupScript -PathType Leaf) 'El smoke seguro existe, pero requiere autorización DBA para CREATE ANY DATABASE y su ejecución no se infiere de este preflight.' $false
Add-Check 'release:tls-and-target-approval' $false 'No aplica al host HTTP local; dev/qa/prod requieren URL HTTPS, certificado, propietario de base, monitorización y aprobación explícita.' $false

$requiredPassed = @($checks | Where-Object { $_.required -and -not $_.passed }).Count -eq 0
$report = [pscustomobject][ordered]@{
    generatedAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
    scope = 'local-only'
    apiBaseUrl = $ApiBaseUrl
    legacyAccess = 'not accessed'
    requiredChecksPassed = $requiredPassed
    checks = $checks
}

$outputFullPath = [System.IO.Path]::GetFullPath($OutputPath)
$outputDirectory = Split-Path -Parent $outputFullPath
if (-not (Test-Path -LiteralPath $outputDirectory -PathType Container)) { New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null }
$report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $outputFullPath -Encoding utf8
Write-Output "Preflight local: $outputFullPath"
Write-Output ("Checks requeridos: {0}; total: {1}." -f ($(if ($requiredPassed) { 'OK' } else { 'FALLÓ' }), $checks.Count))

if (-not $requiredPassed) { exit 1 }
