[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\MATRIZ_REFERENCIAS_CORPUS_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The corpus-reference matrix output must remain under the repository evidence directory.'
}

$requirementsPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\REQUERIMIENTOS_MIGRACION.json'
$corpusPath = Join-Path $resolvedProjectRoot 'evidence\CORPUS_PARIDAD_PRIORITARIO_20261104.json'
$p0PlanPath = Join-Path $resolvedProjectRoot 'evidence\PLAN_EJECUCION_P0_PARIDAD_20261104.json'
$p1PlanPath = Join-Path $resolvedProjectRoot 'evidence\PLAN_EJECUCION_P1_PARIDAD_20261104.json'
$masterPath = Join-Path $resolvedProjectRoot 'MIGRACION_MAESTRA.md'
$backlogPath = Join-Path $resolvedProjectRoot '02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31\13_BACKLOG_MIGRACION.md'
@($requirementsPath, $corpusPath, $p0PlanPath, $p1PlanPath, $masterPath, $backlogPath) | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required Phase 01 corpus reference source was not found: $_" }
}

$requirements = Get-Content -Raw -LiteralPath $requirementsPath | ConvertFrom-Json
$corpus = Get-Content -Raw -LiteralPath $corpusPath | ConvertFrom-Json
$p0Plan = Get-Content -Raw -LiteralPath $p0PlanPath | ConvertFrom-Json
$p1Plan = Get-Content -Raw -LiteralPath $p1PlanPath | ConvertFrom-Json
$masterLines = Get-Content -LiteralPath $masterPath
$backlogLines = Get-Content -LiteralPath $backlogPath
$modernSearchRoots = @(
    (Join-Path $resolvedProjectRoot 'tests'),
    (Join-Path $resolvedProjectRoot 'server'),
    (Join-Path $resolvedProjectRoot 'apps')
)
if (-not (Get-Command rg -ErrorAction SilentlyContinue)) { throw 'The local ripgrep executable is required to resolve modern evidence symbols.' }

function Get-RelativeProjectPath([string]$FullName) {
    return [System.IO.Path]::GetRelativePath($resolvedProjectRoot, $FullName).Replace('\', '/')
}

function Resolve-LegacyReference([string]$Reference) {
    if ($Reference -match '^F\d{2}$') {
        $flow = @($requirements.functional_flows | Where-Object { $_.id -eq $Reference })
        if ($flow.Count -eq 1) {
            return [pscustomobject]@{ reference = $Reference; kind = 'functional-flow'; resolved = $true; source = "$($flow[0].document):$($flow[0].line)" }
        }
    }
    if ($Reference -match '^API-\d{2}$') {
        $api = @($requirements.api_contracts.apis | Where-Object { $_.id -eq $Reference })
        if ($api.Count -eq 1) {
            return [pscustomobject]@{ reference = $Reference; kind = 'api-family'; resolved = $true; source = 'REQUERIMIENTOS_MIGRACION.json:api_contracts' }
        }
    }
    if ($Reference -match '^MIG-\d{3}$') {
        $line = @($masterLines | Select-String -SimpleMatch $Reference | Select-Object -First 1)
        if ($line.Count -eq 1) {
            return [pscustomobject]@{ reference = $Reference; kind = 'migration-traceability'; resolved = $true; source = "MIGRACION_MAESTRA.md:$($line[0].LineNumber)" }
        }
        $line = @($backlogLines | Select-String -SimpleMatch $Reference | Select-Object -First 1)
        if ($line.Count -eq 1) {
            return [pscustomobject]@{ reference = $Reference; kind = 'reverse-engineering-migration-backlog'; resolved = $true; source = "02_INGENIERIA_INVERSA_Y_MIGRACION_2026-10-31/13_BACKLOG_MIGRACION.md:$($line[0].LineNumber)" }
        }
    }
    return [pscustomobject]@{ reference = $Reference; kind = 'unresolved-static-reference'; resolved = $false; source = $null }
}

function Resolve-ModernEvidence([string]$Evidence) {
    if ($Evidence -match '^([^:]+):\s*(.+)$' -and $Matches[1] -match '^(server|tests|apps)/') {
        $path = Join-Path $resolvedProjectRoot ($Matches[1] -replace '/', '\\')
        return [pscustomobject]@{
            evidence = $Evidence
            kind = 'declared-modern-boundary'
            resolved = (Test-Path -LiteralPath $path -PathType Container)
            locations = if (Test-Path -LiteralPath $path -PathType Container) { @((Get-RelativeProjectPath $path)) } else { @() }
        }
    }
    $matches = @(& rg -l -F --glob '*.cs' --glob '*.ts' --glob '*.tsx' -- $Evidence @modernSearchRoots 2>$null | ForEach-Object {
        Get-RelativeProjectPath ([System.IO.Path]::GetFullPath($_))
    } | Sort-Object -Unique)
    return [pscustomobject]@{
        evidence = $Evidence
        kind = 'modern-test-symbol'
        resolved = ($matches.Count -gt 0)
        locations = $matches
    }
}

$plansByCase = @{}
foreach ($planCase in @($p0Plan.cases) + @($p1Plan.cases)) {
    if ($plansByCase.ContainsKey($planCase.caseId)) { throw "Duplicate corpus execution plan for $($planCase.caseId)." }
    $plansByCase[$planCase.caseId] = $planCase
}

if ($corpus.cases.Count -ne 24 -or $plansByCase.Count -ne $corpus.cases.Count) { throw 'Corpus and execution plans do not provide the audited 24-case one-to-one scope.' }

$rows = foreach ($case in $corpus.cases | Sort-Object id) {
    if (-not $plansByCase.ContainsKey($case.id)) { throw "Corpus case has no execution plan: $($case.id)." }
    $planCase = $plansByCase[$case.id]
    $legacyReferences = @($planCase.legacyEvidence | ForEach-Object { Resolve-LegacyReference $_ })
    $modernReferences = @($planCase.modernEvidence | ForEach-Object { Resolve-ModernEvidence $_ })
    [pscustomobject]@{
        caseId = $case.id
        priority = $case.priority
        domain = $case.domain
        fixtureClass = $case.fixtureClass
        legacyReferences = $legacyReferences
        modernEvidenceReferences = $modernReferences
        captureRequirement = $planCase.captureRequirement
        allLegacyReferencesResolved = (@($legacyReferences | Where-Object { -not $_.resolved }).Count -eq 0)
        allModernEvidenceResolved = (@($modernReferences | Where-Object { -not $_.resolved }).Count -eq 0)
        status = 'static-reference-resolved-not-parity'
    }
}

if (($rows.caseId | Sort-Object -Unique).Count -ne $rows.Count) { throw 'Corpus-reference matrix has duplicate case identities.' }

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'static-corpus-reference-matrix-not-parity'
    legacyAccessMode = 'read-only'
    sources = @(
        'CORPUS_PARIDAD_PRIORITARIO_20261104.json',
        'PLAN_EJECUCION_P0_PARIDAD_20261104.json',
        'PLAN_EJECUCION_P1_PARIDAD_20261104.json',
        'REQUERIMIENTOS_MIGRACION.json',
        'MIGRACION_MAESTRA.md',
        '13_BACKLOG_MIGRACION.md'
    )
    counts = [pscustomobject]@{
        cases = $rows.Count
        legacyReferences = @($rows | ForEach-Object { $_.legacyReferences }).Count
        modernEvidenceReferences = @($rows | ForEach-Object { $_.modernEvidenceReferences }).Count
        resolvedLegacyReferences = @($rows | ForEach-Object { $_.legacyReferences } | Where-Object { $_.resolved }).Count
        resolvedModernEvidenceReferences = @($rows | ForEach-Object { $_.modernEvidenceReferences } | Where-Object { $_.resolved }).Count
        unresolvedLegacyReferences = @($rows | ForEach-Object { $_.legacyReferences } | Where-Object { -not $_.resolved }).Count
        unresolvedModernEvidenceReferences = @($rows | ForEach-Object { $_.modernEvidenceReferences } | Where-Object { -not $_.resolved }).Count
    }
    rows = @($rows)
    verification = [pscustomobject]@{
        legacyAccessed = $false
        runtimeExecuted = $false
        legacyWritesPerformed = $false
        contentsCopied = $false
        parityClaimed = $false
    }
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessed = $false
    runtimeExecuted = $false
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 5
