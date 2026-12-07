[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$LegacyRoot = 'D:\EVOLVER\chess.desa.evolverapps.com',
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\MATRIZ_COBERTURA_CONSUMIDORES_CONTRATOS_DINAMICOS_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedLegacyRoot = [System.IO.Path]::GetFullPath($LegacyRoot).TrimEnd([System.IO.Path]::DirectorySeparatorChar)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The dynamic consumer-coverage output must remain under the repository evidence directory.'
}
if (-not (Test-Path -LiteralPath $resolvedLegacyRoot -PathType Container)) { throw "Legacy root was not found: $resolvedLegacyRoot" }

$inventoryPath = Join-Path $resolvedProjectRoot 'evidence\INVENTARIO_CONTRATOS_DINAMICOS_FASE_01_20261104.json'
if (-not (Test-Path -LiteralPath $inventoryPath -PathType Leaf)) { throw "Required dynamic contract inventory was not found: $inventoryPath" }
$inventory = Get-Content -Raw -LiteralPath $inventoryPath | ConvertFrom-Json
if ($inventory.schemaVersion -ne 4 -or $inventory.phase -ne '01' -or $inventory.legacyAccessMode -ne 'read-only') {
    throw 'Dynamic contract inventory is not a supported Phase 01 read-only input.'
}

$sourceExtensions = @('.js', '.ts', '.tsx', '.aspx', '.ascx', '.ashx', '.asmx', '.xml', '.config', '.cs', '.vb')
$literalTermsByApiId = @{
    'API-02' = @('/api/auth/customlogin'); 'API-04' = @('/api/auth/keepalive'); 'API-06' = @('/api/forms/ExecuteSP'); 'API-08' = @('/api/wf/{wfid}/execj')
    'API-19' = @('MessageService.asmx'); 'API-23' = @('/api/sync/repository', '/api/sync/publishpaths'); 'API-24' = @('/api/admin/', '/api/cli/', '/api/datatransfer/', '/mcp')
    'API-26' = @('CustomWS.asmx'); 'API-27' = @('/api/ext/wmc/dataUp'); 'API-28' = @('/api/swagger/v1')
}
$endpointArtifactPathByApiId = @{ 'API-19' = 'WS/MessageService.asmx'; 'API-26' = 'WS/CustomWS.asmx' }

$rows = @(
    $inventory.families | ForEach-Object {
        $producerCount = @($_.producerEvidence).Count
        $consumerCount = @($_.consumerEvidence).Count
        $literalTerms = if ($consumerCount -eq 0) { @($literalTermsByApiId[$_.id]) } else { @() }
        if ($consumerCount -eq 0 -and $literalTerms.Count -eq 0) { throw "Missing literal scan terms for consumer-unconfirmed API family: $($_.id)" }
        $candidatePaths = @()
        if ($literalTerms.Count -gt 0) {
            foreach ($term in $literalTerms) {
                $searchArgs = @('-l', '-i', '--fixed-strings')
                foreach ($extension in $sourceExtensions) { $searchArgs += @('-g', "*$extension") }
                $searchArgs += @($term, $resolvedLegacyRoot)
                $candidatePaths += @(& rg @searchArgs 2>$null | ForEach-Object {
                    $_.Substring($resolvedLegacyRoot.Length).TrimStart('\', '/') -replace '\\', '/'
                })
            }
            $candidatePaths = @($candidatePaths | Sort-Object -Unique)
        }
        $ownEndpointArtifact = $endpointArtifactPathByApiId[$_.id]
        $externalCandidatePaths = @($candidatePaths | Where-Object { $_ -ne $ownEndpointArtifact })
        $routeScanStatus = if ($consumerCount -gt 0) { 'not-required-static-consumer-evidence-already-present' } elseif ($externalCandidatePaths.Count -eq 0) { 'no-external-literal-reference-in-scanned-source' } else { 'external-literal-reference-candidate-not-runtime-confirmed' }
        [pscustomobject]@{
            apiId = $_.id
            name = $_.name
            domains = @($_.domains)
            producerEvidenceCount = $producerCount
            consumerEvidenceCount = $consumerCount
            consumerCoverageStatus = if ($consumerCount -gt 0) { 'static-consumer-evidence-present-not-runtime-confirmed' } else { 'static-consumer-not-confirmed' }
            modernDisposition = $_.modernDisposition
            decisionRequired = $_.decisionRequired
            requiredNextEvidence = if ($consumerCount -gt 0) {
                'Approved capture must verify the static candidate is active, authorized and semantically current before parity or replacement is asserted.'
            } else {
                'Product/Architecture must confirm active consumer/owner or approve retirement before implementation, bridge or compatibility claim.'
            }
            literalRouteScan = [pscustomobject]@{
                sourceExtensions = $sourceExtensions
                literalTerms = $literalTerms
                candidatePaths = $candidatePaths
                externalCandidatePaths = $externalCandidatePaths
                status = $routeScanStatus
                limitation = 'Literal static-source search only. No match does not prove no runtime traffic; a match does not prove an active, authorized or current consumer.'
            }
            evidence = [pscustomobject]@{
                sourceInventory = 'INVENTARIO_CONTRATOS_DINAMICOS_FASE_01_20261104.json'
                staticOnly = $true
                runtimeExecuted = $false
            }
        }
    }
)

if ($rows.Count -ne 28 -or ($rows.apiId | Sort-Object -Unique).Count -ne $rows.Count) { throw 'Dynamic consumer coverage must have one row per API family.' }

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'static-dynamic-consumer-coverage-not-parity'
    legacyAccessMode = 'read-only'
    sourceInventory = 'INVENTARIO_CONTRATOS_DINAMICOS_FASE_01_20261104.json'
    rows = $rows
    counts = [pscustomobject]@{
        apiFamilies = $rows.Count
        withStaticProducerEvidence = @($rows | Where-Object { $_.producerEvidenceCount -gt 0 }).Count
        withStaticConsumerEvidence = @($rows | Where-Object { $_.consumerEvidenceCount -gt 0 }).Count
        withoutStaticConsumerEvidence = @($rows | Where-Object { $_.consumerEvidenceCount -eq 0 }).Count
        consumerUnconfirmedWithNoExternalLiteralReference = @($rows | Where-Object { $_.consumerEvidenceCount -eq 0 -and $_.literalRouteScan.externalCandidatePaths.Count -eq 0 }).Count
        consumerUnconfirmedWithExternalLiteralCandidate = @($rows | Where-Object { $_.consumerEvidenceCount -eq 0 -and $_.literalRouteScan.externalCandidatePaths.Count -gt 0 }).Count
    }
    verification = [pscustomobject]@{
        runtimeExecuted = $false
        legacyWritesPerformed = $false
        requestSent = $false
        responseObserved = $false
        contentsCopied = $false
    }
}

$result | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessMode = 'read-only'
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 5
