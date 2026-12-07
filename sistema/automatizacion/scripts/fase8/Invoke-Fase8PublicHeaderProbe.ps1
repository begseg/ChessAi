[CmdletBinding()]
param(
    [ValidatePattern('^http://(localhost|127\.0\.0\.1|\[::1\])(:\d+)?$')]
    [string]$ApiBaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
$baseUri = [Uri]$ApiBaseUrl
$paths = @('/', '/api/v1/public/bootstrap')
$expectedHeaders = @('X-Content-Type-Options', 'Referrer-Policy', 'Content-Security-Policy')
$results = @()

foreach ($path in $paths) {
    $uri = [Uri]::new($baseUri, $path)
    try {
        $response = Invoke-WebRequest -Uri $uri -Method Get -UseBasicParsing -TimeoutSec 15
    }
    catch {
        $status = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
        throw "Fase 08 public-header probe could not obtain a successful GET for $path (status $status). No state was changed."
    }

    if ([int]$response.StatusCode -lt 200 -or [int]$response.StatusCode -ge 300) { throw "Fase 08 public-header probe expected 2xx for $path. No state was changed." }
    foreach ($headerName in $expectedHeaders) {
        $value = [string]$response.Headers[$headerName]
        $results += [pscustomobject]@{
            Path = $path
            Header = $headerName
            Present = -not [string]::IsNullOrWhiteSpace($value)
            Value = if ([string]::IsNullOrWhiteSpace($value)) { '<missing>' } else { $value }
        }
    }
}

$results | Format-Table -AutoSize
$missing = @($results | Where-Object { -not $_.Present })
[pscustomobject]@{
    ApiBaseUrl = $ApiBaseUrl
    Requests = $paths.Count
    MissingHeaderCount = $missing.Count
    Observation = if ($missing.Count -eq 0) { 'HeadersPresent' } else { 'SecurityHeaderFinding' }
    RequiresFunctionalDecision = $missing.Count -gt 0
    DatabaseMutation = $false
    LegacyAccess = $false
    ExternalProviderAccess = $false
} | Format-List

if ($missing.Count -eq 0) { Write-Output 'Fase 08 public-header probe found the configured headers through loopback GET only.' }
else { Write-Output 'Fase 08 public-header finding recorded. Missing headers require Security/Infra or functional-owner decision; no configuration was changed.' }
