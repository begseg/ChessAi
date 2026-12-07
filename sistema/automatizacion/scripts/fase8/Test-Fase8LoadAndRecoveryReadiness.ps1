[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$securityPath = Join-Path $root 'docs/quality/FASE_08_SEGURIDAD_Y_RECUPERACION.md'
$runbookPath = Join-Path $root 'docs/quality/FASE_08_RUNBOOKS_OPERATIVOS.md'
$dependenciesPath = Join-Path $root 'evidence/fase8/BRECHAS_Y_DEPENDENCIAS_20261105.json'
$dbaPath = Join-Path $root 'evidence/fase8/DBA_RESTORE_EVIDENCE_TEMPLATE.json'

$security = Get-Content -LiteralPath $securityPath -Raw
$runbook = Get-Content -LiteralPath $runbookPath -Raw
$dependencies = Get-Content -LiteralPath $dependenciesPath -Raw | ConvertFrom-Json
$dba = Get-Content -LiteralPath $dbaPath -Raw | ConvertFrom-Json

foreach ($stage in @('Baseline', 'Juego', 'Realtime', 'Academia', 'Resistencia')) {
    if ($security -notmatch [regex]::Escape($stage)) { throw "The Fase 08 load plan is missing stage: $stage" }
}
foreach ($term in @('límite de VU', 'criterio de aborto', 'Host de carga aislado', 'No se ejecutará contra legacy', 'producción', 'proveedor', 'RPO', 'RTO')) {
    if ($security -notmatch [regex]::Escape($term)) { throw "The Fase 08 load/recovery plan is missing required safety control: $term" }
}
foreach ($topic in @('SignalR', 'Outbox', 'Medios', 'Rollback')) {
    if ($runbook -notmatch [regex]::Escape($topic)) { throw "The Fase 08 operational runbook is missing: $topic" }
}
foreach ($prohibitedAction in @('No reiniciar servicios', 'No reprocesar', 'No reintentar publicación', 'no borrar ni sustituir archivos')) {
    if ($runbook -notmatch [regex]::Escape($prohibitedAction)) { throw "The Fase 08 runbook must preserve the non-destructive boundary: $prohibitedAction" }
}
foreach ($gate in @('F8-DBA-001', 'F8-INF-001')) {
    if (-not ($dependencies.items | Where-Object { $_.id -eq $gate -and $_.status -eq 'blocked-external' })) { throw "The Fase 08 load/recovery gate must remain external and open: $gate" }
}
if ($dba.status -ne 'PendingApproval' -or $dba.backupRestored -or $dba.rollbackVerified) {
    throw 'The Fase 08 DBA evidence must remain pending and non-executed.'
}

Write-Output 'Fase 08 load and recovery plan retains stages, abort controls, external gates, and non-destructive boundaries. No API, database, provider, or legacy path was accessed.'
