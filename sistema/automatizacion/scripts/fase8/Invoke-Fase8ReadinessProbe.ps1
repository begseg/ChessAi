[CmdletBinding()]
param(
    [ValidatePattern('^http://(localhost|127\.0\.0\.1|\[::1\])(:\d+)?$')]
    [string]$ApiBaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
$baseUri = [Uri]$ApiBaseUrl
$results = foreach ($path in @('/health/live', '/health/ready', '/openapi/v1.json')) {
    $uri = [Uri]::new($baseUri, $path)
    try {
        $response = Invoke-WebRequest -Uri $uri -Method Get -UseBasicParsing -TimeoutSec 15
        [pscustomobject]@{ Path = $path; StatusCode = [int]$response.StatusCode; Success = $response.StatusCode -ge 200 -and $response.StatusCode -lt 300 }
    }
    catch {
        $statusCode = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
        [pscustomobject]@{ Path = $path; StatusCode = $statusCode; Success = $false }
    }
}

$results | Format-Table -AutoSize
if ($results.Where({ -not $_.Success }).Count -gt 0) { throw 'Fase 08 readiness probe failed. The probe only issued local GET requests and did not modify state.' }
Write-Output 'Fase 08 readiness probe passed using local GET requests only.'
