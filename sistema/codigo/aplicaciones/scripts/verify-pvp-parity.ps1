[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$scriptRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$codeRoot = (Resolve-Path (Join-Path $scriptRoot '..\..')).Path
$webRoot = Join-Path $codeRoot 'aplicaciones\apps\chess-web'
$domainTests = Join-Path $codeRoot 'pruebas\tests\Chess.Domain.Tests\Chess.Domain.Tests.csproj'
$integrationTests = Join-Path $codeRoot 'pruebas\tests\Chess.Api.IntegrationTests\Chess.Api.IntegrationTests.csproj'
$apiProject = Join-Path $codeRoot 'backend\server\Chess.Api\Chess.Api.csproj'
$baseUrl = if ($env:CHESS_E2E_BASE_URL) { $env:CHESS_E2E_BASE_URL.TrimEnd('/') } else { 'http://127.0.0.1:5173' }
$apiBaseUrl = if ($env:CHESS_E2E_API_URL) { $env:CHESS_E2E_API_URL.TrimEnd('/') } else { 'http://127.0.0.1:5080' }
$createdApiProcess = $null
$createdWebProcess = $null
$apiLog = Join-Path ([System.IO.Path]::GetTempPath()) 'chessai-pvp-api.log'
$apiErrorLog = Join-Path ([System.IO.Path]::GetTempPath()) 'chessai-pvp-api-error.log'
$webLog = Join-Path ([System.IO.Path]::GetTempPath()) 'chessai-pvp-web.log'
$webErrorLog = Join-Path ([System.IO.Path]::GetTempPath()) 'chessai-pvp-web-error.log'
$npmCommand = (Get-Command npm.cmd -ErrorAction Stop).Source
$cmdCommand = (Get-Command cmd.exe -ErrorAction Stop).Source

function Assert-LoopbackUrl([string] $url) {
    $uri = [Uri]$url
    if ($uri.Scheme -ne 'http' -or $uri.Host -notin @('127.0.0.1', 'localhost', '::1')) {
        throw "CHESS_E2E_BASE_URL debe ser un origen HTTP loopback; se recibió '$url'."
    }
}

function Invoke-Gate([string] $title, [scriptblock] $command) {
    Write-Host "`n=== $title ===" -ForegroundColor Cyan
    $global:LASTEXITCODE = 0
    & $command
    if ($LASTEXITCODE -ne 0) { throw "$title falló con código $LASTEXITCODE." }
}

function Test-Ready([string] $url) {
    try {
        $response = Invoke-WebRequest -UseBasicParsing -TimeoutSec 2 -Uri "$url/health/ready"
        $contentType = [string]$response.Headers['Content-Type']
        return $response.StatusCode -eq 200 -and
            $contentType -notmatch 'text/html' -and
            ([string]$response.Content) -match '(?i)healthy|ready'
    } catch { return $false }
}

function Test-WebReady([string] $url) {
    try {
        $response = Invoke-WebRequest -UseBasicParsing -TimeoutSec 2 -Uri $url
        return $response.StatusCode -eq 200 -and
            ([string]$response.Headers['Content-Type']) -match 'text/html' -and
            ([string]$response.Content) -match '<div id="root"'
    } catch { return $false }
}

Assert-LoopbackUrl $baseUrl
Assert-LoopbackUrl $apiBaseUrl

try {
    Push-Location $webRoot
    try {
        Invoke-Gate '1/6 Frontend PvP focalizado' {
            & $cmdCommand /d /s /c 'npm exec vitest run -- src/features/chess/SharedChessBoard.test.tsx src/features/chess/ClassroomChessBoard.test.tsx src/features/chess/boardAppearance.test.ts src/routes/GameReplayPage.test.tsx src/routes/GameReplayPageVisualContract.test.ts'
        }
        Invoke-Gate '2/6 Build de producción' { & $cmdCommand /d /s /c 'npm run build' }
        Invoke-Gate '3/6 Lint' { & $cmdCommand /d /s /c 'npm run lint' }
    } finally { Pop-Location }

    Invoke-Gate '4/6 Dominio de partidas' {
        & dotnet test $domainTests --filter 'FullyQualifiedName~GameTests'
    }
    Invoke-Gate '5/6 API y SignalR' {
        & dotnet test $integrationTests --filter 'FullyQualifiedName~GameRealtimeTests'
    }

    if (-not (Test-Ready $apiBaseUrl)) {
        Write-Host "Levantando API local aislada en $apiBaseUrl..." -ForegroundColor Yellow
        $previousAspNetCoreEnvironment = $env:ASPNETCORE_ENVIRONMENT
        try {
            if (-not $previousAspNetCoreEnvironment) { $env:ASPNETCORE_ENVIRONMENT = 'Development' }
            $createdApiProcess = Start-Process dotnet -ArgumentList @('run', '--project', $apiProject, '--no-build', '--no-launch-profile', '--urls', $apiBaseUrl) -WindowStyle Hidden -PassThru -RedirectStandardOutput $apiLog -RedirectStandardError $apiErrorLog
        } finally {
            $env:ASPNETCORE_ENVIRONMENT = $previousAspNetCoreEnvironment
        }
        $ready = $false
        foreach ($attempt in 1..60) {
            if ($createdApiProcess.HasExited) { break }
            if (Test-Ready $apiBaseUrl) { $ready = $true; break }
            Start-Sleep -Milliseconds 500
        }
        if (-not $ready) {
            $diagnostic = @($apiLog, $apiErrorLog) | Where-Object { Test-Path $_ } | ForEach-Object { Get-Content -Raw $_ }
            throw "La API local no quedó lista en $apiBaseUrl.`n$($diagnostic -join "`n")"
        }
    }

    if (-not (Test-WebReady $baseUrl)) {
        Write-Host "Levantando frontend local aislado en $baseUrl..." -ForegroundColor Yellow
        $webUri = [Uri]$baseUrl
        $createdWebProcess = Start-Process $npmCommand -ArgumentList @('run', 'dev', '--', '--host', $webUri.Host, '--port', [string]$webUri.Port, '--strictPort') -WorkingDirectory $webRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput $webLog -RedirectStandardError $webErrorLog
        $webReady = $false
        foreach ($attempt in 1..60) {
            if ($createdWebProcess.HasExited) { break }
            if (Test-WebReady $baseUrl) { $webReady = $true; break }
            Start-Sleep -Milliseconds 500
        }
        if (-not $webReady) {
            $diagnostic = @($webLog, $webErrorLog) | Where-Object { Test-Path $_ } | ForEach-Object { Get-Content -Raw $_ }
            throw "El frontend local no quedó listo en $baseUrl.`n$($diagnostic -join "`n")"
        }
    }

    Push-Location $webRoot
    try {
        $env:CHESS_E2E_BASE_URL = $baseUrl
        Invoke-Gate '6/6 E2E PvP, variantes y geometría' {
            & $cmdCommand /d /s /c 'npx playwright test pvp-variant-appearance.spec.ts'
        }
    } finally { Pop-Location }

    Write-Host "`nCONS-04 / PVP-VAR-01: compuerta PvP completada." -ForegroundColor Green
} finally {
    if ($createdWebProcess -and -not $createdWebProcess.HasExited) {
        Stop-Process -Id $createdWebProcess.Id -Force
        $createdWebProcess.WaitForExit()
    }
    if ($createdApiProcess -and -not $createdApiProcess.HasExited) {
        Stop-Process -Id $createdApiProcess.Id -Force
        $createdApiProcess.WaitForExit()
    }
}
