param(
    [string]$ApiBaseUrl = 'http://127.0.0.1:5080',
    [string]$BrowserChannel = 'chrome'
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot

try {
    $uri = [Uri]$ApiBaseUrl
}
catch {
    throw 'ApiBaseUrl debe ser una URL HTTP local válida.'
}

if ($uri.Scheme -ne 'http' -or $uri.Host -notin @('127.0.0.1', 'localhost', '::1')) {
    throw 'El smoke E2E solo permite un host HTTP de loopback.'
}

$health = Invoke-WebRequest -Uri "$($uri.GetLeftPart([System.UriPartial]::Authority))/health/ready" -UseBasicParsing -TimeoutSec 5
if ($health.StatusCode -ne 200) {
    throw "El host local no está listo: HTTP $($health.StatusCode)."
}

$previousBaseUrl = $env:CHESS_E2E_BASE_URL
$previousChannel = $env:CHESS_E2E_BROWSER_CHANNEL
try {
    $env:CHESS_E2E_BASE_URL = $uri.GetLeftPart([System.UriPartial]::Authority)
    $env:CHESS_E2E_BROWSER_CHANNEL = $BrowserChannel
    Push-Location (Join-Path $projectRoot 'apps/chess-web')
    try {
        npm run test:e2e
        if ($LASTEXITCODE -ne 0) { throw "El smoke E2E falló con código $LASTEXITCODE." }
    }
    finally {
        Pop-Location
    }
}
finally {
    if ($null -eq $previousBaseUrl) { Remove-Item Env:\CHESS_E2E_BASE_URL -ErrorAction SilentlyContinue } else { $env:CHESS_E2E_BASE_URL = $previousBaseUrl }
    if ($null -eq $previousChannel) { Remove-Item Env:\CHESS_E2E_BROWSER_CHANNEL -ErrorAction SilentlyContinue } else { $env:CHESS_E2E_BROWSER_CHANNEL = $previousChannel }
}
