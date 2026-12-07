[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$LegacyRoot = 'D:\EVOLVER\chess.desa.evolverapps.com',
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $ProjectRoot 'evidence\INVENTARIO_CALLSITES_HTTP_DIRECTOS_LEGACY_FASE_01_20261104.json'
}

$resolvedProjectRoot = [System.IO.Path]::GetFullPath($ProjectRoot)
$resolvedLegacyRoot = [System.IO.Path]::GetFullPath($LegacyRoot).TrimEnd([System.IO.Path]::DirectorySeparatorChar)
$resolvedOutputPath = [System.IO.Path]::GetFullPath($OutputPath)
$evidenceRoot = [System.IO.Path]::GetFullPath((Join-Path $resolvedProjectRoot 'evidence'))
if (-not (Test-Path -LiteralPath $resolvedLegacyRoot -PathType Container)) { throw "Legacy root was not found: $resolvedLegacyRoot" }
if (-not $resolvedOutputPath.StartsWith($evidenceRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw 'The direct HTTP call-site inventory output must remain under the repository evidence directory.'
}

$surfacePath = Join-Path $resolvedProjectRoot 'evidence\INVENTARIO_SUPERFICIE_HTTP_DIRECTA_LEGACY_FASE_01_20261104.json'
if (-not (Test-Path -LiteralPath $surfacePath -PathType Leaf)) { throw "Required direct HTTP-surface inventory was not found: $surfacePath" }
$surface = Get-Content -Raw -LiteralPath $surfacePath | ConvertFrom-Json
if ($surface.schemaVersion -ne 2 -or $surface.phase -ne '01' -or $surface.legacyAccessMode -ne 'read-only') {
    throw 'Direct HTTP-surface inventory is not a supported Phase 01 read-only input.'
}

function Get-MethodTokens([string]$Window) {
    return @([regex]::Matches($Window, '(?i)\b(?:type|method)\s*[:=]\s*["''](?<value>GET|POST|PUT|PATCH|DELETE)["'']') |
        ForEach-Object { $_.Groups['value'].Value.ToUpperInvariant() } |
        Sort-Object -Unique)
}

$records = [System.Collections.Generic.List[object]]::new()
foreach ($endpointRecord in $surface.records) {
    $endpointFileName = [System.IO.Path]::GetFileName($endpointRecord.legacySource.path)
    foreach ($candidatePath in @($endpointRecord.staticConsumers.externalCandidatePaths)) {
        $sourcePath = [System.IO.Path]::GetFullPath((Join-Path $resolvedLegacyRoot ($candidatePath -replace '/', '\\')))
        if (-not $sourcePath.StartsWith($resolvedLegacyRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Static call-site path escapes legacy root: $candidatePath"
        }
        if (-not (Test-Path -LiteralPath $sourcePath -PathType Leaf)) { throw "Static call-site source was not found: $candidatePath" }

        $source = Get-Content -Raw -LiteralPath $sourcePath
        $matches = @([regex]::Matches($source, [regex]::Escape($endpointFileName), [System.Text.RegularExpressions.RegexOptions]::IgnoreCase))
        if ($matches.Count -eq 0) { throw "Static call-site source no longer contains endpoint filename: $candidatePath" }

        $windows = foreach ($match in $matches) {
            $start = [Math]::Max(0, $match.Index - 350)
            $length = [Math]::Min($source.Length - $start, 700)
            $source.Substring($start, $length)
        }
        $joinedWindow = $windows -join "`n"
        $hasJqueryAjax = $joinedWindow -match '(?i)\$\s*\.ajax\s*\('
        $hasFetch = $joinedWindow -match '(?i)\bfetch\s*\('
        $hasXmlHttpRequest = $joinedWindow -match '(?i)\bXMLHttpRequest\b'
        $hasFormData = $joinedWindow -match '(?i)\bFormData\b'
        $hasJsonSignal = $joinedWindow -match '(?i)\bdataType\s*[:=]\s*["'']json|application/json|\bJSON\s*\.'
        $hasSuccessSignal = $joinedWindow -match '(?i)\bsuccess\s*[:=]|\.then\s*\('
        $hasErrorSignal = $joinedWindow -match '(?i)\berror\s*[:=]|\.catch\s*\('
        $hasUrlConstruction = $joinedWindow -match '(?i)\burl\s*[:=]|\.open\s*\('
        $methodTokens = Get-MethodTokens $joinedWindow
        $formDataFieldNames = @([regex]::Matches($joinedWindow, '(?i)\b(?:formData|fd|data)\s*\.\s*append\s*\(\s*["''](?<name>[^"'']+)["'']') |
            ForEach-Object { $_.Groups['name'].Value } |
            Sort-Object -Unique)
        $callMode = if ($hasJqueryAjax -or $hasFetch -or $hasXmlHttpRequest) { 'client-request-syntax-candidate' } elseif ($hasUrlConstruction) { 'url-construction-syntax-candidate' } else { 'literal-reference-only' }

        $records.Add([pscustomobject]@{
            id = "direct-http-callsite:$($endpointRecord.id):$candidatePath"
            endpointRecordId = $endpointRecord.id
            endpoint = $endpointRecord.endpoint
            endpointFileName = $endpointFileName
            legacySource = [pscustomobject]@{ path = $candidatePath }
            literalOccurrences = $matches.Count
            staticSignals = [pscustomobject]@{
                callMode = $callMode
                jqueryAjax = $hasJqueryAjax
                fetch = $hasFetch
                xmlHttpRequest = $hasXmlHttpRequest
                formData = $hasFormData
                formDataFieldNames = $formDataFieldNames
                json = $hasJsonSignal
                successHandler = $hasSuccessSignal
                errorHandler = $hasErrorSignal
                urlConstruction = $hasUrlConstruction
                declaredHttpMethodTokens = $methodTokens
            }
            evidence = [pscustomobject]@{
                sourceMode = 'direct-static-read-only'
                runtimeExecuted = $false
                requestSent = $false
                responseObserved = $false
                contentCopied = $false
            }
            limitation = 'Windowed syntax signals around a literal endpoint filename only; they do not prove that this source is active, that the call executes, the effective HTTP method, payload schema, authorization, response schema or error behavior.'
            status = 'static-callsite-cataloged-not-parity'
        })
    }
}

if (($records.id | Sort-Object -Unique).Count -ne $records.Count) { throw 'Direct HTTP call-site inventory has duplicate identifiers.' }

$result = [pscustomobject]@{
    schemaVersion = 1
    phase = '01'
    status = 'direct-static-read-only-http-callsite-catalog'
    legacyAccessMode = 'read-only'
    directHttpSurfaceInventory = 'INVENTARIO_SUPERFICIE_HTTP_DIRECTA_LEGACY_FASE_01_20261104.json'
    records = @($records)
    counts = [pscustomobject]@{
        callSites = $records.Count
        endpointsWithCallSites = @($records.endpointRecordId | Sort-Object -Unique).Count
        clientRequestSyntaxCandidates = @($records | Where-Object { $_.staticSignals.callMode -eq 'client-request-syntax-candidate' }).Count
        urlConstructionSyntaxCandidates = @($records | Where-Object { $_.staticSignals.callMode -eq 'url-construction-syntax-candidate' }).Count
        literalReferenceOnly = @($records | Where-Object { $_.staticSignals.callMode -eq 'literal-reference-only' }).Count
        formDataSignals = @($records | Where-Object { $_.staticSignals.formData }).Count
        jsonSignals = @($records | Where-Object { $_.staticSignals.json }).Count
        successHandlerSignals = @($records | Where-Object { $_.staticSignals.successHandler }).Count
        errorHandlerSignals = @($records | Where-Object { $_.staticSignals.errorHandler }).Count
        declaredHttpMethodTokenSites = @($records | Where-Object { $_.staticSignals.declaredHttpMethodTokens.Count -gt 0 }).Count
        formDataFieldNameSites = @($records | Where-Object { $_.staticSignals.formDataFieldNames.Count -gt 0 }).Count
        distinctFormDataFieldNames = @($records | ForEach-Object { $_.staticSignals.formDataFieldNames } | Sort-Object -Unique)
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
    staticCallSitesRead = $records.Count
    runtimeExecuted = $false
    legacyWritesPerformed = $false
    output = $resolvedOutputPath
    counts = $result.counts
} | ConvertTo-Json -Depth 5
