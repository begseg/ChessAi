[CmdletBinding()]
param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 5081
)

$ErrorActionPreference = 'Stop'

$listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
if ($null -ne $listener) { throw "The isolated smoke port $Port is already in use." }

$randomBytes = [byte[]]::new(18)
[System.Security.Cryptography.RandomNumberGenerator]::Fill($randomBytes)
$suffix = [Guid]::NewGuid().ToString('N')
$baseUrl = "http://127.0.0.1:$Port"
$apiProcess = $null
$env:BootstrapAdmin__Email = "smoke-game-admin-$suffix@local.test"
$env:BootstrapAdmin__Password = "Aa1!$([Convert]::ToBase64String($randomBytes).TrimEnd('=').Replace('+', 'A').Replace('/', 'B'))"
$env:CHESS_SMOKE_ADMIN_EMAIL = $env:BootstrapAdmin__Email
$env:CHESS_SMOKE_ADMIN_PASSWORD = $env:BootstrapAdmin__Password
$env:CHESS_SMOKE_BASE_URL = $baseUrl

try {
    $apiProcess = Start-Process -FilePath dotnet -ArgumentList "run --no-build --project server/Chess.Api/Chess.Api.csproj -- --urls $baseUrl" -WorkingDirectory 'D:\EVOLVER\ChessAI' -WindowStyle Hidden -PassThru
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try { if ((Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/health/ready" -TimeoutSec 2).StatusCode -eq 200) { $ready = $true; break } } catch {}
        Start-Sleep -Milliseconds 500
    }
    if (-not $ready) { throw 'Isolated local API did not become ready.' }
    node scripts/smoke-realtime-game.cjs
    if ($LASTEXITCODE -ne 0) { throw 'Realtime game smoke failed.' }
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) { Stop-Process -Id $apiProcess.Id -ErrorAction SilentlyContinue }
    Remove-Item Env:BootstrapAdmin__Email -ErrorAction SilentlyContinue
    Remove-Item Env:BootstrapAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_SMOKE_ADMIN_EMAIL -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_SMOKE_ADMIN_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_SMOKE_BASE_URL -ErrorAction SilentlyContinue
}
