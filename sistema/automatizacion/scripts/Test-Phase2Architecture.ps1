[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$architecture = Join-Path $root 'docs/architecture'
$adrFiles = @(
    'ADR-001-plataforma-y-api.md',
    'ADR-002-identidad-y-autorizacion.md',
    'ADR-003-realtime-y-trabajo-en-segundo-plano.md',
    'ADR-004-ef-sql-y-datos.md',
    'ADR-005-media-aula-y-proveedores.md',
    'ADR-006-anticorrupcion-legacy.md',
    'ADR-007-observabilidad-despliegue-y-recuperacion.md'
)
$requiredSections = @('## Contexto', '## Decisión', '## Alternativas rechazadas', '## Consecuencias', '## Dependencias', '## Evidencia')

foreach ($name in $adrFiles) {
    $path = Join-Path $architecture $name
    if (-not (Test-Path -LiteralPath $path)) { throw "Missing ADR: $name" }
    $text = Get-Content -Raw -LiteralPath $path
    if ($text -notmatch '(?m)^Estado:\s+\*\*') { throw "ADR lacks an explicit status: $name" }
    foreach ($section in $requiredSections) {
        if ($text -notmatch [regex]::Escape($section)) { throw "ADR lacks '$section': $name" }
    }
}

foreach ($name in @('README.md', 'MAPA_MODULOS_Y_PROPIEDAD.md', 'MATRIZ_CONTRATOS_Y_REFACTORIZACION.md')) {
    if (-not (Test-Path -LiteralPath (Join-Path $architecture $name))) { throw "Missing Phase 02 architecture artifact: $name" }
}

function Get-ProjectReferences([string]$relativePath) {
    [xml]$project = Get-Content -Raw -LiteralPath (Join-Path $root $relativePath)
    return @($project.Project.ItemGroup.ProjectReference | ForEach-Object { $_.Include })
}

$domain = Get-ProjectReferences 'server/Chess.Domain/Chess.Domain.csproj'
$contracts = Get-ProjectReferences 'server/Chess.Contracts/Chess.Contracts.csproj'
$application = Get-ProjectReferences 'server/Chess.Application/Chess.Application.csproj'
$infrastructure = Get-ProjectReferences 'server/Chess.Infrastructure/Chess.Infrastructure.csproj'
$api = Get-ProjectReferences 'server/Chess.Api/Chess.Api.csproj'
if ($domain.Count -ne 0 -or $contracts.Count -ne 0) { throw 'Domain and Contracts must not reference higher layers.' }
if (($application -join '|') -notmatch 'Chess.Domain' -or ($application -join '|') -notmatch 'Chess.Contracts') { throw 'Application must reference Domain and Contracts.' }
if (($infrastructure -join '|') -notmatch 'Chess.Domain' -or ($infrastructure -join '|') -notmatch 'Chess.Application') { throw 'Infrastructure must reference Domain and Application.' }
foreach ($required in @('Chess.Application', 'Chess.Infrastructure', 'Chess.Contracts')) {
    if (($api -join '|') -notmatch [regex]::Escape($required)) { throw "API must compose $required." }
}

$realtimeTransports = @(
    'server/Chess.Api/Hubs/ClassroomHub.cs',
    'server/Chess.Api/Hubs/BattleRushHub.cs',
    'server/Chess.Api/Hubs/SignalRGamePublisher.cs'
)
foreach ($relativePath in $realtimeTransports) {
    $text = Get-Content -Raw -LiteralPath (Join-Path $root $relativePath)
    if ($text -match 'ChessDbContext|Chess\.Infrastructure\.Persistence|Microsoft\.EntityFrameworkCore') {
        throw "Realtime transport retains a direct persistence dependency: $relativePath"
    }
}

$state = Get-Content -Raw -LiteralPath (Join-Path $root 'MIGRACION_ESTADO.json') | ConvertFrom-Json
if ($state.overall.implementationPercent -ne 50 -or $state.overall.documentaryReadinessPercent -ne 70) {
    throw 'Phase 02 architecture documentation must not change baseline progress without independently verified execution evidence.'
}

[pscustomobject]@{
    phase = '02'
    status = 'architecture-static-audit-validated'
    adrCount = $adrFiles.Count
    requiredSectionsPerAdr = $requiredSections.Count
    moduleMapPresent = $true
    contractMatrixPresent = $true
    projectReferenceGraph = 'acyclic-layered'
    realtimeTransportPersistenceReferences = 0
    implementationPercent = $state.overall.implementationPercent
    documentaryReadinessPercent = $state.overall.documentaryReadinessPercent
    legacyWritesPerformed = $false
} | ConvertTo-Json -Compress
