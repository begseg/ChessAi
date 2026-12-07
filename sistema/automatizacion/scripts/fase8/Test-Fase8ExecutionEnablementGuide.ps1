[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$guidePath = Join-Path $root 'docs/quality/FASE_08_GUIA_HABILITACION_EJECUCION.md'
$dependenciesPath = Join-Path $root 'evidence/fase8/BRECHAS_Y_DEPENDENCIAS_20261105.json'
$manifestPath = Join-Path $root 'evidence/fase8/MANIFIESTO_EJECUCION_CASOS_20261105.json'

$guide = Get-Content -LiteralPath $guidePath -Raw
$dependencies = Get-Content -LiteralPath $dependenciesPath -Raw | ConvertFrom-Json
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json

foreach ($gate in @('F8-QA-001', 'F8-SEC-001', 'F8-DBA-001', 'F8-INF-001', 'F8-BIZ-001')) {
    if ($guide -notmatch [regex]::Escape($gate)) { throw "The Fase 08 enablement guide is missing gate: $gate" }
    if (-not ($dependencies.items | Where-Object { $_.id -eq $gate })) { throw "The Fase 08 dependency register is missing gate: $gate" }
}

foreach ($term in @('qa-f8-*', 'loopback', 'RESULTADOS_E2E_TEMPLATE.json', 'no constituye aprobación', 'no autoriza crear fixtures')) {
    if ($guide -notmatch [regex]::Escape($term)) { throw "The Fase 08 enablement guide is missing a safe-execution boundary: $term" }
}

foreach ($forbidden in @('legacy', 'producción', 'pagos reales', 'Jitsi real', 'proveedor externo', 'backup, restore, rollback')) {
    if ($guide -notmatch [regex]::Escape($forbidden)) { throw "The Fase 08 enablement guide must prohibit: $forbidden" }
}

foreach ($caseId in @('E2E-PUB-01', 'E2E-GAM-01', 'E2E-ACA-01', 'E2E-AUL-01', 'E2E-ADM-01', 'E2E-ERR-01', 'TOR-01', 'PAY-02', 'TRN-02', 'SOC-01', 'MED-01', 'RT-01', 'RT-02')) {
    if ($guide -notmatch [regex]::Escape($caseId)) { throw "The Fase 08 enablement guide does not map required case: $caseId" }
    if ($caseId -notlike 'E2E-*' -and -not ($manifest.cases | Where-Object { $_.id -eq $caseId })) { throw "The Fase 08 manifest is missing mapped case: $caseId" }
}

Write-Output 'Fase 08 execution-enablement guide maps external gates to safe, non-executing evidence requirements. No API, database, provider, or legacy path was accessed.'
