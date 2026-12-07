[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$manifestPath = Join-Path $root 'evidence/fase8/MANIFIESTO_EJECUCION_CASOS_20261105.json'
$matrixPath = Join-Path $root 'docs/quality/FASE_08_MATRIZ_CALIDAD.md'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
$matrix = Get-Content -LiteralPath $matrixPath -Raw
$expectedIds = @('IDN-01','IDN-02','IDN-03','GAM-01','GAM-02','GAM-03','TOR-01','TOR-02','ACA-01','ACA-02','AUL-01','AUL-02','PAY-01','PAY-02','TRN-01','TRN-02','SOC-01','MED-01','ADM-01','ADM-02','RT-01','RT-02')

if ($manifest.phase -ne '08' -or $manifest.percentageChange -ne 'none') { throw 'The Fase 08 execution manifest must not alter progress or phase.' }
if (@($manifest.cases).Count -ne $expectedIds.Count) { throw 'The Fase 08 execution manifest must cover every P0/P1 matrix case exactly once.' }
if ((@($manifest.cases.id | Sort-Object -Unique)).Count -ne $expectedIds.Count) { throw 'Fase 08 execution case IDs must be unique.' }

foreach ($id in $expectedIds) {
    $case = @($manifest.cases | Where-Object { $_.id -eq $id })
    if ($case.Count -ne 1) { throw "Execution manifest is missing matrix case: $id" }
    if ($matrix -notmatch [regex]::Escape("| $id |")) { throw "Matrix case is absent from the P0/P1 quality matrix: $id" }
    foreach ($field in @('priority','state','actor','fixture','gate','evidence')) {
        if ([string]::IsNullOrWhiteSpace([string]$case[0].$field)) { throw "Execution manifest case $id lacks $field." }
    }
    if ($case[0].state -eq 'executed' -or $case[0].state -eq 'approved') { throw "Fase 08 manifest cannot claim execution or approval without an individual result artifact: $id" }
}

foreach ($forbidden in @('legacy','production','real payment','Jitsi provider','external storage','email provider')) {
    if ($manifest.prohibited -notcontains $forbidden) { throw "Fase 08 execution manifest must prohibit: $forbidden" }
}
if (@($manifest.executionLogRequired).Count -lt 8) { throw 'Fase 08 execution manifest must require a complete, non-sensitive result log.' }

Write-Output 'Fase 08 execution manifest covers all 22 P0/P1 cases without claiming execution, approval, or legacy parity. No API, database, provider, or legacy path was accessed.'
