[CmdletBinding()]
param(
    [ValidatePattern('^https?://')]
    [string]$ApiBaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'

$origin = [Uri]$ApiBaseUrl
if ($origin.Host -notin @('localhost', '127.0.0.1', '::1')) { throw 'The notification smoke only permits a local ChessFace API.' }
$baseUrl = $origin.GetLeftPart([System.UriPartial]::Authority)
$env:CHESS_SMOKE_BASE_URL = $baseUrl

try {
    $response = Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/health/ready" -TimeoutSec 10
    if ($response.StatusCode -ne 200) { throw 'The local API is not ready.' }

    node scripts/smoke-realtime-notifications.cjs
    if ($LASTEXITCODE -ne 0) { throw 'Notification realtime smoke failed.' }
}
finally {
    Remove-Item Env:CHESS_SMOKE_BASE_URL -ErrorAction SilentlyContinue
}
