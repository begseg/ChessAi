[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$path = Join-Path $root 'evidence/fase8/MATRIZ_GATES_CIERRE_20261105.json'
if (-not (Test-Path -LiteralPath $path)) { throw 'Fase 08 closure-gate matrix is missing.' }

$matrix = Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
$required = @('F8-REQ-01', 'F8-REQ-02', 'F8-REQ-03', 'F8-REQ-04', 'F8-REQ-05', 'F8-REQ-06', 'F8-REQ-07')
if ($matrix.phase -ne '08' -or $matrix.overallStatus -ne 'open-external-and-functional-gates' -or $matrix.percentageChange -ne 'none' -or $matrix.legacyAccess -ne 'none' -or $matrix.databaseMutation -ne 'none') { throw 'Fase 08 closure-gate matrix must remain open and non-mutating.' }
if (@($matrix.requirements).Count -ne $required.Count -or @($matrix.requirements.id | Select-Object -Unique).Count -ne $required.Count) { throw 'Fase 08 closure-gate matrix must cover every required preparation gate exactly once.' }
foreach ($id in $required) {
    $entry = @($matrix.requirements | Where-Object { $_.id -eq $id })
    if ($entry.Count -ne 1 -or [string]::IsNullOrWhiteSpace([string]$entry[0].requirement) -or @($entry[0].evidence).Count -eq 0 -or [string]::IsNullOrWhiteSpace([string]$entry[0].gate)) { throw "Fase 08 closure-gate matrix is incomplete for $id." }
}
if (-not ($matrix.requirements | Where-Object { $_.state -in @('blocked-functional-regression', 'verified-local-regression') }) -or -not ($matrix.requirements | Where-Object { $_.state -eq 'blocked-external-owners-assigned' })) { throw 'Fase 08 closure-gate matrix must retain local regression evidence and external blockers.' }
if (@($matrix.prohibitedClaims).Count -lt 4) { throw 'Fase 08 closure-gate matrix must prohibit premature closure claims.' }

Write-Output 'Fase 08 closure-gate matrix covers every preparation requirement while retaining functional and external gates. No API, database, provider, or legacy path was accessed.'
