[CmdletBinding()]
param(
    [ValidatePattern('^http://(localhost|127\.0\.0\.1|\[::1\])(:\d+)?$')]
    [string]$ApiBaseUrl = 'http://127.0.0.1:5080',
    [string]$BrowserChannel = 'chrome'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$webRoot = Join-Path $root 'apps/chess-web'
$config = Join-Path $root 'scripts/fase8/playwright.config.ts'
if (-not (Test-Path -LiteralPath $config) -or -not (Test-Path -LiteralPath $webRoot)) { throw 'Fase 08 Playwright assets are missing.' }

$hadBaseUrl = Test-Path Env:FASE8_E2E_BASE_URL
$hadBrowserChannel = Test-Path Env:CHESS_E2E_BROWSER_CHANNEL
$previousBaseUrl = $env:FASE8_E2E_BASE_URL
$previousBrowserChannel = $env:CHESS_E2E_BROWSER_CHANNEL
$env:FASE8_E2E_BASE_URL = $ApiBaseUrl
$env:CHESS_E2E_BROWSER_CHANNEL = $BrowserChannel
Push-Location $webRoot
try {
    npx playwright test --config $config
    if ($LASTEXITCODE -ne 0) { throw "Fase 08 public E2E failed with exit code $LASTEXITCODE." }
}
finally {
    if ($hadBaseUrl) { $env:FASE8_E2E_BASE_URL = $previousBaseUrl } else { Remove-Item Env:FASE8_E2E_BASE_URL -ErrorAction SilentlyContinue }
    if ($hadBrowserChannel) { $env:CHESS_E2E_BROWSER_CHANNEL = $previousBrowserChannel } else { Remove-Item Env:CHESS_E2E_BROWSER_CHANNEL -ErrorAction SilentlyContinue }
    Pop-Location
}

Write-Output 'Fase 08 public E2E passed. It used anonymous GET/navigation only and did not create accounts or modify state.'
