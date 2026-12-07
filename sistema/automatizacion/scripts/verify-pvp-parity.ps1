[CmdletBinding()]
param(
    [string]$BaseUrl = "http://127.0.0.1:5080"
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$webRoot = Join-Path $repoRoot "apps\chess-web"
$domainTests = Join-Path $repoRoot "tests\Chess.Domain.Tests\Chess.Domain.Tests.csproj"
$apiTests = Join-Path $repoRoot "tests\Chess.Api.IntegrationTests\Chess.Api.IntegrationTests.csproj"
$previousBaseUrl = $env:CHESS_E2E_BASE_URL
$apiProcess = $null

$origin = [Uri]$BaseUrl
if ($origin.Scheme -ne "http" -or $origin.Host -notin @("127.0.0.1", "localhost", "::1")) {
    throw "PVP-TST sólo permite un host HTTP loopback."
}

function Invoke-Checked {
    param(
        [Parameter(Mandatory = $true)][string]$Label,
        [Parameter(Mandatory = $true)][string]$FilePath,
        [string[]]$ArgumentList = @()
    )

    Write-Host "`n=== $Label ===" -ForegroundColor Cyan
    & $FilePath @ArgumentList
    $exitCode = $LASTEXITCODE
    if ($exitCode -ne 0) {
        throw "$Label finalizó con código $exitCode."
    }
}

function Test-ApiReady {
    try {
        $response = Invoke-WebRequest -UseBasicParsing -Uri "$BaseUrl/health/ready" -TimeoutSec 2
        return $response.StatusCode -eq 200
    }
    catch {
        return $false
    }
}

function Ensure-LocalApi {
    if (Test-ApiReady) { return }

    Write-Host "`n=== Host local aislado ===" -ForegroundColor Cyan
    $project = Join-Path $repoRoot "server\Chess.Api\Chess.Api.csproj"
    $script:apiProcess = Start-Process -FilePath "dotnet" `
        -ArgumentList @("run", "--no-build", "--project", $project, "--", "--urls", $BaseUrl) `
        -WorkingDirectory $repoRoot -WindowStyle Hidden -PassThru

    $deadline = [DateTime]::UtcNow.AddSeconds(60)
    while ([DateTime]::UtcNow -lt $deadline) {
        if ($apiProcess.HasExited) {
            throw "El host local terminó antes de quedar disponible."
        }
        if (Test-ApiReady) {
            Write-Host "API local disponible en $BaseUrl."
            return
        }
        Start-Sleep -Milliseconds 500
    }
    throw "La API local no quedó disponible en 60 segundos."
}

try {
    Push-Location $webRoot
    Invoke-Checked "Frontend PvP focalizado" "npm.cmd" @(
        "test", "--", "--run",
        "src/routes/GameReplayPage.test.tsx",
        "src/features/chess/ClassroomChessBoard.test.tsx",
        "src/features/chess/gameIdentity.test.ts",
        "src/features/chess/gameMoveProblem.test.ts",
        "src/features/chess/authoritativeClock.test.ts"
    )
    Invoke-Checked "Build de producción" "npm.cmd" @("run", "build")
    Invoke-Checked "Lint" "npm.cmd" @("run", "lint")
    Pop-Location

    Invoke-Checked "Dominio de partidas" "dotnet" @("test", $domainTests, "--filter", "FullyQualifiedName~Games.GameTests", "--no-restore")
    Invoke-Checked "API y SignalR de partida" "dotnet" @("test", $apiTests, "--filter", "FullyQualifiedName~GameRealtimeTests", "--no-restore")

    Ensure-LocalApi
    Push-Location $webRoot
    $env:CHESS_E2E_BASE_URL = $BaseUrl
    Invoke-Checked "PvP real con dos navegadores y ocho viewports" "npm.cmd" @("run", "test:e2e", "--", "e2e/game-challenge.spec.ts")
    Pop-Location

    Write-Host "`nPVP-TST verificado correctamente." -ForegroundColor Green
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) {
        Stop-Process -Id $apiProcess.Id -Force
        $apiProcess.WaitForExit()
    }
    if ((Get-Location).Path -ne $repoRoot) {
        Set-Location $repoRoot
    }
    $env:CHESS_E2E_BASE_URL = $previousBaseUrl
}
