[CmdletBinding()]
param(
    [ValidatePattern('^http://(localhost|127\.0\.0\.1|\[::1\])(:\d+)?$')]
    [string]$ApiBaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
$baseUri = [Uri]$ApiBaseUrl
$expectations = @(
    [pscustomobject]@{ Path = '/api/v1/session'; ExpectedStatus = 401 },
    [pscustomobject]@{ Path = '/api/v1/games/mine'; ExpectedStatus = 401 },
    [pscustomobject]@{ Path = '/api/v1/learning/mine'; ExpectedStatus = 401 },
    [pscustomobject]@{ Path = '/api/v1/admin/summary'; ExpectedStatus = 401 },
    [pscustomobject]@{ Path = '/api/v1/admin/migration/xml/staging'; ExpectedStatus = 401 },
    [pscustomobject]@{ Path = '/api/v1/admin/payments'; ExpectedStatus = 401 },
    [pscustomobject]@{ Path = '/api/v1/public/bootstrap'; ExpectedStatus = 200 },
    [pscustomobject]@{ Path = '/api/v1/public/rankings/standard'; ExpectedStatus = 200 }
)

$results = foreach ($expectation in $expectations) {
    $uri = [Uri]::new($baseUri, $expectation.Path)
    try {
        $response = Invoke-WebRequest -Uri $uri -Method Get -UseBasicParsing -TimeoutSec 15
        $actual = [int]$response.StatusCode
    }
    catch {
        $actual = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
    }

    [pscustomobject]@{
        Path = $expectation.Path
        ExpectedStatus = $expectation.ExpectedStatus
        ActualStatus = $actual
        Success = $actual -eq $expectation.ExpectedStatus
    }
}

$results | Format-Table -AutoSize
if ($results.Where({ -not $_.Success }).Count -gt 0) { throw 'Anonymous authorization probe failed. Only local GET requests were issued; no state was changed.' }
Write-Output 'Fase 08 anonymous authorization probe passed using local GET requests only.'
