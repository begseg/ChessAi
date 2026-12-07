[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$runbookPath = Join-Path $root 'docs/quality/FASE_08_RUNBOOKS_OPERATIVOS.md'
if (-not (Test-Path -LiteralPath $runbookPath)) { throw 'Fase 08 operational runbook document is missing.' }

$runbook = Get-Content -LiteralPath $runbookPath -Raw
foreach ($section in @('SignalR', 'Outbox', 'Medios', 'Rollback', 'Criterio de salida')) {
    if ($runbook -notmatch [regex]::Escape($section)) { throw "Fase 08 operational runbooks must cover: $section" }
}
foreach ($owner in @('Infra', 'DBA', 'Seguridad', 'QA')) {
    if ($runbook -notmatch [regex]::Escape($owner)) { throw "Fase 08 operational runbooks must assign: $owner" }
}
if ($runbook -notmatch 'No reiniciar servicios' -or $runbook -notmatch 'No reprocesar' -or $runbook -notmatch 'sin ejecutarlo') { throw 'Fase 08 operational runbooks must retain their non-destructive boundary.' }
if ($runbook -match '(?i)legacy.*(consulta|lectura|ejecut)|Database\.Migrate|sqlcmd|backup database|restore database') { throw 'Fase 08 operational runbooks must not include legacy access or executable database operations.' }

Write-Output 'Fase 08 operational runbooks cover SignalR, outbox, media, and rollback with non-destructive boundaries. No API, database, provider, or legacy path was accessed.'
