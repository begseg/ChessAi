[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\GUIA_EJECUCION_PARIDAD_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The parity execution guide output must remain under the repository evidence directory.'
}

$corpusPath = Join-Path $resolvedProjectRoot 'evidence\CORPUS_PARIDAD_PRIORITARIO_20261104.json'
$p0PlanPath = Join-Path $resolvedProjectRoot 'evidence\PLAN_EJECUCION_P0_PARIDAD_20261104.json'
$p1PlanPath = Join-Path $resolvedProjectRoot 'evidence\PLAN_EJECUCION_P1_PARIDAD_20261104.json'
$executionPath = Join-Path $resolvedProjectRoot 'evidence\REGISTRO_EJECUCION_PARIDAD_FASE_01_20261104.json'
@($corpusPath, $p0PlanPath, $p1PlanPath, $executionPath) | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required parity evidence was not found: $_" }
}

$corpus = Get-Content -Raw -LiteralPath $corpusPath | ConvertFrom-Json
$p0Plan = Get-Content -Raw -LiteralPath $p0PlanPath | ConvertFrom-Json
$p1Plan = Get-Content -Raw -LiteralPath $p1PlanPath | ConvertFrom-Json
$execution = Get-Content -Raw -LiteralPath $executionPath | ConvertFrom-Json
if ($corpus.legacyAccessMode -ne 'read-only' -or $execution.status -ne 'prepared-no-executions') { throw 'Guide inputs must preserve Phase 01 read-only/no-execution boundaries.' }

$plans = @{}
@($p0Plan.cases) + @($p1Plan.cases) | ForEach-Object { $plans[$_.caseId] = $_ }
$results = @{}
$execution.cases | ForEach-Object { $results[$_.caseId] = $_ }

$cases = @(
    $corpus.cases | ForEach-Object {
        $plan = $plans[$_.id]
        $result = $results[$_.id]
        if ($null -eq $plan -or $null -eq $result) { throw "Corpus case $($_.id) does not have a plan and result record." }
        [pscustomobject]@{
            caseId = $_.id
            priority = $_.priority
            domain = $_.domain
            roles = $_.roles
            scenario = $_.scenario
            fixtureClass = $_.fixtureClass
            acceptanceOwner = $_.owner
            expectedLegacy = $_.expectedLegacy
            expectedModern = $_.expectedModern
            expectedFailure = $_.expectedFailure
            currentResult = $result.result
            currentClassification = $result.comparisonClassification
            staticLegacyEvidence = $plan.legacyEvidence
            candidateModernEvidence = $plan.modernEvidence
            captureRequirement = $plan.captureRequirement
            manualProcedure = @(
                'Obtain the fixture class and approval stated in captureRequirement; do not use production identities, payment references, tokens, cookies, private media or secrets.',
                'When explicitly authorized, execute the observed legacy scenario in a read-only/non-destructive context and preserve only redacted evidence referenced by case ID.',
                'Execute the listed candidate modern evidence against the new local environment; use only chess_local test data where a write is necessary.',
                'Compare expectedLegacy, expectedModern and expectedFailure; record equivalent, partial, absent, intentional-difference or blocked without changing a not-run result prematurely.',
                'Update the execution register only with fixture, legacy/modern evidence, QA executor, ISO-8601 date, QA reference and required approvals.'
            )
            status = 'reproducible-manual-guide-not-executed'
        }
    }
)

$guide = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'prepared-manual-reproducible-guide-no-executions'
    legacyAccessMode = 'read-only'
    prohibitedData = @('passwords', 'tokens', 'cookies', 'PII', 'payment references', 'private media', 'provider signatures')
    caseCount = $cases.Count
    cases = $cases
}

$guide | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessed = $false
    writesPerformed = $true
    output = $resolvedOutputPath
    caseCount = $cases.Count
} | ConvertTo-Json -Depth 3
