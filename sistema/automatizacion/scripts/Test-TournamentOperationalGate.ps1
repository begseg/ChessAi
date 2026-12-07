[CmdletBinding()]
param(
    [switch]$SkipBuild
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$runbook = Join-Path $root 'docs/operations/TOURNAMENT_OPERATIONS_RUNBOOK.md'
if (-not (Test-Path -LiteralPath $runbook -PathType Leaf)) { throw 'Tournament operations runbook is missing.' }
$runbookText = Get-Content -Raw -LiteralPath $runbook
foreach ($required in @(
    'tournament.arena_lobby_stale',
    'tournament.arena_game_reference_orphaned',
    'tournament.swiss_round_missing',
    'tournament.round_completion_pending',
    'No ejecutar SQL ad hoc',
    'RondaActivaRecuperada',
    'RPO/RTO')) {
    if ($runbookText -notmatch [regex]::Escape($required)) { throw "Runbook is missing required control: $required" }
}

Push-Location $root
try {
    & dotnet test tests/Chess.Domain.Tests/Chess.Domain.Tests.csproj -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Tournament domain regression failed.' }

    & dotnet test tests/Chess.Api.IntegrationTests/Chess.Api.IntegrationTests.csproj -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'Complete API/realtime/operational regression failed.' }

    & npm.cmd run test --prefix apps/chess-web -- --run
    if ($LASTEXITCODE -ne 0) { throw 'Complete React regression failed.' }

    if (-not $SkipBuild) {
        & dotnet build server/Chess.Api/Chess.Api.csproj -c Release --no-restore
        if ($LASTEXITCODE -ne 0) { throw 'Release API build failed.' }
        & npm.cmd run build --prefix apps/chess-web
        if ($LASTEXITCODE -ne 0) { throw 'TypeScript/Vite build failed.' }
    }

    Write-Output 'TOR-TST gate passed: tests, load/recovery diagnostics, runbook controls and requested builds are verified. No migration, publication, provider or legacy write was executed.'
}
finally {
    Pop-Location
}
