[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$manifestPath = Join-Path $root 'evidence/fase8/MANIFIESTO_EJECUCION_CASOS_20261105.json'
$ledgerPath = Join-Path $root 'evidence/fase8/RESULTADOS_E2E_TEMPLATE.json'
$matrixPath = Join-Path $root 'docs/quality/FASE_08_MATRIZ_CALIDAD.md'

foreach ($path in @($manifestPath, $ledgerPath, $matrixPath)) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Fase 08 evidence-ledger artifact missing: $path" }
}

$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$ledger = Get-Content -LiteralPath $ledgerPath -Raw | ConvertFrom-Json
$matrix = Get-Content -LiteralPath $matrixPath -Raw
$caseIds = @($manifest.cases | ForEach-Object { $_.id })

if ($caseIds.Count -ne 22 -or @($caseIds | Select-Object -Unique).Count -ne 22) { throw 'The evidence ledger requires exactly 22 unique manifest case IDs.' }
if ($ledger.status -ne 'prepared-no-executions' -or $ledger.percentageChange -ne 'none' -or $ledger.legacyAccess -ne 'none' -or $ledger.databaseMutation -ne 'none') { throw 'The evidence ledger template must remain unexecuted and must not claim migration, legacy access, or database mutation.' }
if (@($ledger.pendingCaseIds).Count -ne 22 -or @($ledger.pendingCaseIds | Select-Object -Unique).Count -ne 22 -or (Compare-Object $caseIds @($ledger.pendingCaseIds))) { throw 'Every manifest case must have exactly one pending evidence-ledger entry.' }

foreach ($caseId in $caseIds) {
    if ($matrix -notmatch [regex]::Escape("| $caseId |")) { throw "The quality matrix is missing manifest case $caseId." }
}

$requiredFields = @($manifest.executionLogRequired)
if (@($ledger.requiredRecordFields).Count -ne $requiredFields.Count -or (Compare-Object $requiredFields @($ledger.requiredRecordFields))) { throw 'The ledger record schema must match the manifest evidence schema.' }

foreach ($record in @($ledger.records)) {
    foreach ($field in $requiredFields) {
        if ([string]::IsNullOrWhiteSpace([string]$record.$field)) { throw "Evidence record is missing required field: $field" }
    }
    if ($record.caseId -notin $caseIds) { throw "Evidence record has an unknown case ID: $($record.caseId)" }
    if ($record.result -notin @($ledger.permittedResults)) { throw "Evidence record uses a forbidden result: $($record.result)" }
    if ($record.loopbackUrl -notmatch '^https?://(localhost|127\.0\.0\.1)(:\d+)?(/|$)') { throw "Evidence record must only reference a loopback URL: $($record.loopbackUrl)" }
    $serializedRecord = $record | ConvertTo-Json -Depth 8
    foreach ($prohibited in @($ledger.prohibitedEvidence)) {
        if ($serializedRecord -match [regex]::Escape($prohibited)) { throw "Evidence record contains prohibited evidence marker: $prohibited" }
    }
}

Write-Output 'Fase 08 evidence ledger is traceable to all 22 P0/P1 cases and remains non-executing. No API, database, provider, or legacy path was accessed.'
