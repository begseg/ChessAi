[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\TEMPLATES_FIXTURES_P1_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The P1 fixture-template output must remain under the repository evidence directory.'
}

$corpusPath = Join-Path $resolvedProjectRoot 'evidence\CORPUS_PARIDAD_PRIORITARIO_20261104.json'
$planPath = Join-Path $resolvedProjectRoot 'evidence\PLAN_EJECUCION_P1_PARIDAD_20261104.json'
@($corpusPath, $planPath) | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required Phase 01 P1 source was not found: $_" }
}

$corpus = Get-Content -Raw -LiteralPath $corpusPath | ConvertFrom-Json
$plan = Get-Content -Raw -LiteralPath $planPath | ConvertFrom-Json
$p1Cases = @($corpus.cases | Where-Object { $_.priority -eq 'P1' })
if ($p1Cases.Count -ne 7 -or $plan.cases.Count -ne 7) { throw 'The audited Phase 01 P1 corpus or plan does not have seven cases.' }

$templateDefinitions = @{
    'PAR-TOURN-002' = [pscustomobject]@{ actors = @('player-a', 'player-b', 'administrator', 'spectator'); inputs = @('approved-arena-scoring-rule', 'approved-expiry-rule', 'spectator-visibility-state') }
    'PAR-MEDIA-001' = [pscustomobject]@{ actors = @('teacher', 'academy-owner', 'administrator', 'non-operator-student'); inputs = @('authorized-classroom-lifecycle', 'redacted-jitsi-room-contract', 'sequential-fragment-metadata') }
    'PAR-STUDY-001' = [pscustomobject]@{ actors = @('study-owner', 'active-guest', 'revoked-guest', 'foreign-user'); inputs = @('sanitized-fen-pgn', 'private-study-state', 'guest-revocation-state') }
    'PAR-TRAIN-001' = [pscustomobject]@{ actors = @('player', 'administrator'); inputs = @('approved-topic-mode-rule', 'active-puzzle', 'inactive-puzzle', 'attempt-state') }
    'PAR-TRAIN-002' = [pscustomobject]@{ actors = @('player-a', 'player-b', 'administrator'); inputs = @('approved-difficulty-rule', 'approved-score-rule', 'terminal-battle-state') }
    'PAR-PROFILE-001' = [pscustomobject]@{ actors = @('player-a', 'player-b'); inputs = @('approved-profile-privacy-scope', 'synthetic-directional-friend-state', 'isolated-preference-state') }
    'PAR-COMPAT-001' = [pscustomobject]@{ actors = @('migration-administrator', 'administrator'); inputs = @('sanitized-envelope-error-shape', 'approved-allow-list-mapping', 'quarantined-unknown-workflow') }
}

if (Compare-Object -ReferenceObject ($p1Cases.id | Sort-Object) -DifferenceObject ($templateDefinitions.Keys | Sort-Object)) {
    throw 'P1 fixture-template definitions do not match the P1 corpus.'
}

$templates = foreach ($case in $p1Cases | Sort-Object id) {
    $planCase = @($plan.cases | Where-Object { $_.caseId -eq $case.id })
    if ($planCase.Count -ne 1) { throw "P1 plan has no unique case for $($case.id)." }
    $definition = $templateDefinitions[$case.id]
    [pscustomobject]@{
        caseId = $case.id
        fixtureClass = $case.fixtureClass
        actors = $definition.actors
        requiredInputs = $definition.inputs
        captureRequirement = $planCase[0].captureRequirement
        approvalOwner = $case.owner
        safety = [pscustomobject]@{
            symbolicOnly = $true
            prohibitsLegacyRuntimeCall = $true
            prohibitsLegacyWrite = $true
            prohibitsPersonalData = $true
            prohibitsSecret = $true
        }
    }
}

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'prepared-approval-required'
    legacyAccessMode = 'read-only'
    rule = 'Templates contain symbolic actors and values only. They do not authorize a capture, extract, provider call, database write or a parity result.'
    cases = @($templates)
}

$result | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessed = $false
    runtimeExecuted = $false
    writesPerformed = $true
    output = $resolvedOutputPath
    templateCount = $result.cases.Count
} | ConvertTo-Json -Depth 4
