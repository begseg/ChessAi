[CmdletBinding()]
param(
    [ValidatePattern('^https?://')]
    [string]$ApiBaseUrl = 'http://localhost:5080'
)

$ErrorActionPreference = 'Stop'
$origin = [Uri]$ApiBaseUrl
if ($origin.Host -notin @('localhost', '127.0.0.1', '::1')) { throw 'The Arena realtime smoke only permits a local ChessFace API.' }
$baseUrl = $origin.GetLeftPart([System.UriPartial]::Authority)
$env:CHESS_SMOKE_BASE_URL = $baseUrl

try {
    if ([string]::IsNullOrWhiteSpace($env:CHESS_SMOKE_ADMIN_EMAIL) -or [string]::IsNullOrWhiteSpace($env:CHESS_SMOKE_ADMIN_PASSWORD)) { throw 'Set CHESS_SMOKE_ADMIN_EMAIL and CHESS_SMOKE_ADMIN_PASSWORD for a disposable local Administrator before running this smoke.' }
    $response = Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/health/ready" -TimeoutSec 10
    if ($response.StatusCode -ne 200) { throw 'The local API is not ready.' }
    node (Join-Path $PSScriptRoot 'smoke-arena-realtime.cjs')
    if ($LASTEXITCODE -ne 0) { throw 'Arena realtime smoke failed.' }
}
finally {
    Remove-Item Env:CHESS_SMOKE_BASE_URL -ErrorAction SilentlyContinue
}
