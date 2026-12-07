[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$LegacyRoot = 'D:\EVOLVER\chess.desa.evolverapps.com',
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_SUPERFICIE_HTTP_DIRECTA_LEGACY_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedLegacyRoot = [System.IO.Path]::GetFullPath($LegacyRoot).TrimEnd([System.IO.Path]::DirectorySeparatorChar)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not (Test-Path -LiteralPath $resolvedLegacyRoot -PathType Container)) { throw "Legacy root was not found: $resolvedLegacyRoot" }
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The direct HTTP-surface inventory output must remain under the repository evidence directory.'
}

$dynamicContractPath = Join-Path $resolvedProjectRoot 'evidence\INVENTARIO_CONTRATOS_DINAMICOS_FASE_01_20261104.json'
if (-not (Test-Path -LiteralPath $dynamicContractPath -PathType Leaf)) { throw "Required Phase 01 dynamic contract inventory was not found: $dynamicContractPath" }
$dynamicContracts = Get-Content -Raw -LiteralPath $dynamicContractPath | ConvertFrom-Json

$knownFamilyByEndpoint = @{
    '/Handlers/FUHandler.ashx' = 'API-12'
    '/WS/MessageService.asmx' = 'API-19'
    '/WS/CustomWS.asmx' = 'API-26'
}
$staticConsumerExtensions = @('.js', '.ts', '.tsx', '.aspx', '.ascx', '.ashx', '.asmx', '.xml', '.config', '.cs', '.vb')

function Get-Domain([string]$Path) {
    switch -Regex ($Path) {
        '(?i)Login' { return 'identity' }
        '(?i)ProfilePhoto' { return 'media' }
        '(?i)FUHandler' { return 'media' }
        '(?i)Theme' { return 'frontend' }
        default { return 'api' }
    }
}

$endpointFiles = Get-ChildItem -LiteralPath $resolvedLegacyRoot -Recurse -File -Force | Where-Object { $_.Extension -in @('.ashx', '.asmx') } | Sort-Object FullName
$records = [System.Collections.Generic.List[object]]::new()
foreach ($file in $endpointFiles) {
    $relativePath = $file.FullName.Substring($resolvedLegacyRoot.Length).TrimStart('\', '/') -replace '\\', '/'
    $endpoint = '/' + $relativePath
    $text = Get-Content -Raw -LiteralPath $file.FullName
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
    $isHandler = $file.Extension -eq '.ashx'
    $hasWebMethod = $text -match '(?i)\bWebMethod\b'
    $hasProcessRequest = $text -match '(?i)\bProcessRequest\b'
    $hasMultipartSignal = $text -match '(?i)HttpPostedFile|Request\.Files|multipart'
    $declaredClass = @([regex]::Matches($text, '(?i)\bClass\s*=\s*["''](?<value>[^"'']+)["'']') | ForEach-Object { $_.Groups['value'].Value } | Sort-Object -Unique)
    $declaredCodeBehind = @([regex]::Matches($text, '(?i)\bCodeBehind\s*=\s*["''](?<value>[^"'']+)["'']') | ForEach-Object { $_.Groups['value'].Value } | Sort-Object -Unique)
    $requestKeys = @([regex]::Matches($text, '(?i)(?:(?:context\.)?Request(?:\.(?:QueryString|Form|Params|Headers|Cookies))?|(?:context\.)?Request)\s*\[\s*["''](?<name>[^"'']+)["'']\s*\]') | ForEach-Object { $_.Groups['name'].Value } | Sort-Object -Unique)
    $responseContentTypes = @([regex]::Matches($text, '(?i)(?:ContentType|ContentEncoding)\s*=\s*["''](?<value>[^"'']+)["'']') | ForEach-Object { $_.Groups['value'].Value } | Sort-Object -Unique)
    $hasResponseWriteSignal = $text -match '(?i)\b(?:context\.)?Response\.(?:Write|BinaryWrite)\b|\b(?:context\.)?Response\.Output\.Write\b'
    $hasResponseRedirectSignal = $text -match '(?i)\b(?:context\.)?Response\.Redirect\b'
    $consumerSearchArgs = @('-l', '-i', '--fixed-strings')
    foreach ($extension in $staticConsumerExtensions) {
        $consumerSearchArgs += @('-g', "*$extension")
    }
    $consumerSearchArgs += @($file.Name, $resolvedLegacyRoot)
    $staticConsumerCandidates = @(& rg @consumerSearchArgs 2>$null | ForEach-Object {
        $_.Substring($resolvedLegacyRoot.Length).TrimStart('\', '/') -replace '\\', '/'
    } | Sort-Object -Unique)
    $externalStaticConsumerCandidates = @($staticConsumerCandidates | Where-Object { $_ -ne $relativePath })
    $familyId = if ($knownFamilyByEndpoint.ContainsKey($endpoint)) { $knownFamilyByEndpoint[$endpoint] } else { $null }
    $records.Add([pscustomobject]@{
        id = "direct-http:$relativePath"
        type = if ($isHandler) { 'ashx-handler' } else { 'asmx-service' }
        legacySource = [pscustomobject]@{
            path = $relativePath
            sha256 = $hash
            sizeBytes = $file.Length
        }
        endpoint = $endpoint
        purpose = if ($isHandler) { 'Direct HTTP handler discovered from its legacy source filename; detailed behavior remains unobserved.' } else { 'Direct ASMX service discovered from its legacy source filename; detailed operation behavior remains unobserved.' }
        actorsRoles = 'not-observed-in-static-direct-surface-scan'
        inputsOutputs = 'not-observed-in-static-direct-surface-scan; only safe code-shape signals are recorded'
        dependencies = @('legacy-http-runtime-not-invoked')
        legacyData = [pscustomobject]@{
            domain = Get-Domain $relativePath
            hasWebMethodDeclaration = $hasWebMethod
            hasProcessRequestSignal = $hasProcessRequest
            hasMultipartUploadSignal = $hasMultipartSignal
            existingDynamicFamilyId = $familyId
        }
        staticContract = [pscustomobject]@{
            declaredHandlerClasses = $declaredClass
            declaredCodeBehindFiles = $declaredCodeBehind
            requestKeyNames = $requestKeys
            declaredResponseContentTypes = $responseContentTypes
            hasProcessRequestSymbol = $hasProcessRequest
            hasRequestFilesSymbol = $hasMultipartSignal
            hasResponseWriteSymbol = $hasResponseWriteSignal
            hasResponseRedirectSymbol = $hasResponseRedirectSignal
            limitation = 'Syntax-level source signals only; they do not establish an HTTP method, active consumer, authorization, request schema, response schema, runtime error contract or endpoint reachability.'
        }
        staticConsumers = [pscustomobject]@{
            sourceExtensions = $staticConsumerExtensions
            candidatePaths = $staticConsumerCandidates
            externalCandidatePaths = $externalStaticConsumerCandidates
            limitation = 'Literal source references only; a match can be stale, conditional or non-executable and does not prove an active consumer, authorization or traffic.'
        }
        modernState = if ($familyId) { "already listed by $familyId as a static contract; direct source still does not prove active behavior" } else { 'no individual entry in the existing dynamic-family catalog; disposition must be decided before replacement or retirement' }
        evidence = [pscustomobject]@{
            sourceMode = 'direct-static-read-only'
            runtimeExecuted = $false
            contentCopied = $false
            hashAlgorithm = 'SHA-256'
        }
        gap = 'Capture authorized request/response/error/authorization evidence, identify active consumer and decide preserve, replace or retire without executing the legacy handler.'
        status = if ($familyId) { 'static-direct-endpoint-cataloged-existing-family-not-parity' } else { 'static-direct-endpoint-cataloged-family-gap-not-parity' }
    })
}

if ($records.Count -ne 7) { throw "Unexpected direct HTTP endpoint artifact count: $($records.Count)." }
if (($records.id | Sort-Object -Unique).Count -ne $records.Count) { throw 'Direct HTTP-surface inventory has duplicate identifiers.' }

$result = [pscustomobject]@{
    schemaVersion = 2
    phase = '01'
    status = 'direct-static-read-only-http-surface-catalog'
    legacyAccessMode = 'read-only'
    sourceInventory = 'INVENTARIO_ESTRUCTURA_FUENTES_LEGACY_FASE_01_20261104.json'
    dynamicContractInventory = 'INVENTARIO_CONTRATOS_DINAMICOS_FASE_01_20261104.json'
    counts = [pscustomobject]@{
        endpointArtifacts = $records.Count
        ashxHandlers = @($records | Where-Object { $_.type -eq 'ashx-handler' }).Count
        asmxServices = @($records | Where-Object { $_.type -eq 'asmx-service' }).Count
        mappedToExistingDynamicFamily = @($records | Where-Object { $null -ne $_.legacyData.existingDynamicFamilyId }).Count
        dynamicFamilyGaps = @($records | Where-Object { $null -eq $_.legacyData.existingDynamicFamilyId }).Count
        multipartSignals = @($records | Where-Object { $_.legacyData.hasMultipartUploadSignal }).Count
        webMethodSignals = @($records | Where-Object { $_.legacyData.hasWebMethodDeclaration }).Count
        declaredHandlerClasses = @($records | Where-Object { $_.staticContract.declaredHandlerClasses.Count -gt 0 }).Count
        declaredCodeBehindFiles = @($records | Where-Object { $_.staticContract.declaredCodeBehindFiles.Count -gt 0 }).Count
        explicitResponseContentTypeSignals = @($records | Where-Object { $_.staticContract.declaredResponseContentTypes.Count -gt 0 }).Count
        responseRedirectSignals = @($records | Where-Object { $_.staticContract.hasResponseRedirectSymbol }).Count
        staticConsumerCandidates = @($records | ForEach-Object { $_.staticConsumers.candidatePaths }).Count
        externalStaticConsumerCandidates = @($records | ForEach-Object { $_.staticConsumers.externalCandidatePaths }).Count
        endpointsWithExternalStaticConsumerCandidates = @($records | Where-Object { $_.staticConsumers.externalCandidatePaths.Count -gt 0 }).Count
    }
    records = @($records)
    verification = [pscustomobject]@{
        runtimeExecuted = $false
        legacyWritesPerformed = $false
        contentsCopied = $false
        requestSent = $false
        responseObserved = $false
    }
}

$result | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $resolvedOutputPath -Encoding utf8

[pscustomobject]@{
    phase = '01'
    legacyAccessMode = 'read-only'
    endpointArtifactsRead = $records.Count
    runtimeExecuted = $false
    legacyWritesPerformed = $false
    contentsCopied = $false
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 5
