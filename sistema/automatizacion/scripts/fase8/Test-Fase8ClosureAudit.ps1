[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$requiredFiles = @(
    'docs/quality/FASE_08_MATRIZ_CALIDAD.md',
    'docs/quality/FASE_08_E2E_Y_FIXTURES.md',
    'docs/quality/FASE_08_SEGURIDAD_Y_RECUPERACION.md',
    'docs/quality/FASE_08_RUNBOOKS_OPERATIVOS.md',
    'docs/quality/FASE_08_AUTOMATIZACION_NEGATIVA.md',
    'evidence/fase8/fixtures/SINTETICOS_E2E_Y_SEGURIDAD.json',
    'evidence/fase8/MANIFIESTO_EJECUCION_CASOS_20261105.json',
    'evidence/fase8/RESULTADOS_E2E_TEMPLATE.json',
    'evidence/fase8/BRECHAS_Y_DEPENDENCIAS_20261105.json',
    'evidence/fase8/EJECUCION_INICIAL_20261105.json',
    'evidence/fase8/AUDITORIA_CIERRE_PREPARACION_20261105.md',
    'BITACORA_DESARROLLO.md'
)

foreach ($relativePath in $requiredFiles) {
    if (-not (Test-Path -LiteralPath (Join-Path $root $relativePath))) { throw "Closure audit is missing required artifact: $relativePath" }
}

$manifest = Get-Content -LiteralPath (Join-Path $root 'evidence/fase8/MANIFIESTO_EJECUCION_CASOS_20261105.json') -Raw | ConvertFrom-Json
$ledger = Get-Content -LiteralPath (Join-Path $root 'evidence/fase8/RESULTADOS_E2E_TEMPLATE.json') -Raw | ConvertFrom-Json
$fixtures = Get-Content -LiteralPath (Join-Path $root 'evidence/fase8/fixtures/SINTETICOS_E2E_Y_SEGURIDAD.json') -Raw | ConvertFrom-Json
$dependencies = Get-Content -LiteralPath (Join-Path $root 'evidence/fase8/BRECHAS_Y_DEPENDENCIAS_20261105.json') -Raw | ConvertFrom-Json
$execution = Get-Content -LiteralPath (Join-Path $root 'evidence/fase8/EJECUCION_INICIAL_20261105.json') -Raw | ConvertFrom-Json
$closure = Get-Content -LiteralPath (Join-Path $root 'evidence/fase8/AUDITORIA_CIERRE_PREPARACION_20261105.md') -Raw
$bitacora = Get-Content -LiteralPath (Join-Path $root 'BITACORA_DESARROLLO.md') -Raw

if (@($manifest.cases).Count -ne 22 -or @($fixtures.identities).Count -lt 6 -or @($fixtures.negativeVectors).Count -lt 6) { throw 'The closure audit requires the complete P0/P1 manifest and synthetic fixture corpus.' }
if ($ledger.status -ne 'prepared-no-executions' -or @($ledger.pendingCaseIds).Count -ne 22 -or @($ledger.records).Count -ne 0) { throw 'The closure audit requires an unexecuted evidence ledger for every P0/P1 case.' }
if ($manifest.percentageChange -ne 'none' -or $execution.percentageChange -ne 'none') { throw 'Fase 08 closure artifacts must not change migration percentages.' }
if ($execution.legacyAccess -ne 'none' -or $dependencies.legacyAccess -ne 'none' -or $dependencies.databaseMutation -ne 'none') { throw 'Fase 08 closure artifacts must retain the no-legacy/no-database-mutation boundary.' }

foreach ($owner in @('QA', 'DBA', 'Seguridad', 'Infraestructura')) {
    if (-not ($dependencies.items | Where-Object { $_.owner -eq $owner })) { throw "Closure audit is missing the required external gate owner: $owner" }
}
foreach ($finding in @('F8-UI-001', 'F8-API-001')) {
    if (-not ($execution.qualityFindings | Where-Object { $_.id -eq $finding })) { throw "Closure audit is missing quality finding: $finding" }
}
foreach ($testName in @('Jitsi', 'XmlEvidenceRecords', 'XmlStaging_RequiresAHexFingerprint')) {
    $historicalFinding = @($execution.regressionFailures | Where-Object { $_.test -match $testName })
    if ($historicalFinding.Count -ne 1 -or $historicalFinding[0].status -ne 'resolved-local-regression') { throw "Closure audit must preserve the resolved local regression evidence: $testName." }
}
if ($closure -notmatch 'No está cerrada' -or $closure -notmatch 'No verde' -or $closure -match '(?i)paridad aceptada|cierre aprobado') { throw 'Closure audit must remain open and must not claim parity or closure approval.' }
if ($bitacora -notmatch 'Fase 08: preflight seguro consolidado' -or $bitacora -notmatch 'Fase 08: E2E público de accesibilidad') { throw 'Bitácora must preserve current Fase 08 execution evidence.' }

Write-Output 'Fase 08 closure audit passed: preparation artifacts are complete, while functional and external gates remain explicitly open. No API, database, provider, or legacy path was accessed.'
