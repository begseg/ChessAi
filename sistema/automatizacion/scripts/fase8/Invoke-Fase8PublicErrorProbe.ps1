[CmdletBinding()]
param(
    [ValidatePattern('^http://(localhost|127\.0\.0\.1|\[::1\])(:\d+)?$')]
    [string]$ApiBaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
$baseUri = [Uri]$ApiBaseUrl
$uri = [Uri]::new($baseUri, '/api/v1/fase8-route-does-not-exist')
$statusCode = 0
$contentType = ''

try {
    $response = Invoke-WebRequest -Uri $uri -Method Get -UseBasicParsing -TimeoutSec 15
    $statusCode = [int]$response.StatusCode
    $contentType = [string]$response.Headers['Content-Type']
}
catch {
    if (-not $_.Exception.Response) { throw }
    $statusCode = [int]$_.Exception.Response.StatusCode
    $contentType = [string]$_.Exception.Response.Headers['Content-Type']
}

$isApiNotFound = $statusCode -eq 404
$isSpaFallback = $statusCode -eq 200 -and $contentType -match 'text/html'
if (-not $isApiNotFound -and -not $isSpaFallback) {
    throw "Unexpected public error-route response: status=$statusCode contentType=$contentType. Only one local GET request was issued."
}

[pscustomobject]@{
    Path = $uri.AbsolutePath
    StatusCode = $statusCode
    ContentType = $contentType
    Observation = if ($isApiNotFound) { 'ApiNotFound' } else { 'SpaFallbackFinding' }
    RequiresFunctionalDecision = -not $isApiNotFound
} | Format-List

if ($isSpaFallback) {
    Write-Output 'Fase 08 finding: a nonexistent API route reaches the SPA fallback. No state was changed; Fase 08 does not alter routing.'
}
else {
    Write-Output 'Fase 08 public error probe observed a local API 404 without state change.'
}
