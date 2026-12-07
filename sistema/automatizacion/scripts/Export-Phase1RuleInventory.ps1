[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_REGLAS_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The rule inventory output must remain under the repository evidence directory.'
}

$requirementsPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\REQUERIMIENTOS_MIGRACION.json'
if (-not (Test-Path -LiteralPath $requirementsPath -PathType Leaf)) {
    throw "Phase 01 source inventory was not found: $requirementsPath"
}

$requirements = Get-Content -Raw -LiteralPath $requirementsPath | ConvertFrom-Json
$flowState = @{
    'F01' = 'partial-modern-implementation-groups-05-06'
    'F02' = 'partial-modern-implementation-group-06'
    'F03' = 'partial-modern-implementation-group-07'
    'F04' = 'partial-modern-implementation-groups-11-13'
    'F05' = 'partial-modern-implementation-group-12'
    'F06' = 'partial-modern-implementation-group-09'
    'F07' = 'partial-modern-implementation-groups-11-15'
    'F08' = 'partial-modern-implementation-group-10'
    'F09' = 'partial-modern-implementation-groups-03-14'
}

$rules = @(
    $requirements.business_rules | ForEach-Object {
        $source = $_.source
        [pscustomobject]@{
            id = $_.id
            legacySource = [pscustomobject]@{
                path = $source.path
                line = $source.line
                kind = $source.class
                method = $source.method
            }
            purpose = $_.description
            flowId = $_.flow
            confidence = $_.confidence
            actorsRoles = 'not-declared-at-rule-level; resolve from the linked functional flow and approved fixture'
            inputsOutputs = $_.observed_behavior
            dependencies = @($source.class, $source.method, "flow:$($_.flow)") | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
            legacyData = 'not-extracted-in-phase-01; use only an approved anonymized fixture if characterization is authorized'
            modernState = if ($flowState.ContainsKey($_.flow)) { $flowState[$_.flow] } else { 'unmapped-to-modern-behavior' }
            evidence = [pscustomobject]@{
                staticValidationCandidate = $_.validation_candidate
                runtimeExecuted = $false
            }
            gap = 'Requires authorized fixture/capture, role and data characterization, then QA comparison or an explicit approved redesign decision.'
            status = 'static-cataloged-not-parity'
        }
    }
)

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'static-read-only-rule-catalog'
    legacyAccessMode = 'read-only'
    source = '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31/REQUERIMIENTOS_MIGRACION.json:business_rules'
    generatedFromSourceSnapshot = $requirements.source_snapshot
    ruleCount = $rules.Count
    ruleFields = @('legacySource', 'purpose', 'actorsRoles', 'inputsOutputs', 'dependencies', 'legacyData', 'modernState', 'evidence', 'gap', 'status')
    rules = $rules
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessed = $false
    writesPerformed = $true
    output = $resolvedOutputPath
    ruleCount = $rules.Count
} | ConvertTo-Json -Depth 3
