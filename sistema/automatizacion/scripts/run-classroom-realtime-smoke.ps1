[CmdletBinding()]
param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 5082
)

$ErrorActionPreference = 'Stop'

$listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
if ($null -ne $listener) { throw "The isolated smoke port $Port is already in use." }

$randomBytes = [byte[]]::new(18)
$randomGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $randomGenerator.GetBytes($randomBytes) } finally { $randomGenerator.Dispose() }
$suffix = [Guid]::NewGuid().ToString('N')
$baseUrl = "http://127.0.0.1:$Port"
$apiProcess = $null
$adminEmail = "smoke-admin-$suffix@local.test"
$adminPassword = "Aa1!$([Convert]::ToBase64String($randomBytes).TrimEnd('=').Replace('+', 'A').Replace('/', 'B'))"
$env:BootstrapAdmin__Email = $adminEmail
$env:BootstrapAdmin__Password = $adminPassword
$env:CHESS_SMOKE_ADMIN_EMAIL = $adminEmail
$env:CHESS_SMOKE_ADMIN_PASSWORD = $adminPassword
$env:CHESS_SMOKE_BASE_URL = $baseUrl
$logStem = Join-Path $env:TEMP "chess-classroom-smoke-$suffix"
$stdoutLog = "$logStem.out"
$stderrLog = "$logStem.err"

try {
    $apiProcess = Start-Process -FilePath dotnet -ArgumentList "run --no-build --project server/Chess.Api/Chess.Api.csproj -- --urls $baseUrl" -WorkingDirectory 'D:\EVOLVER\ChessAI' -WindowStyle Hidden -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog -PassThru
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try {
            $response = Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/health/ready" -TimeoutSec 2
            if ($response.StatusCode -eq 200) { $ready = $true; break }
        } catch {}
        Start-Sleep -Milliseconds 500
    }
    if (-not $ready) { throw 'Local API did not become ready.' }
    Start-Sleep -Milliseconds 500
    node scripts/smoke-classroom-realtime.cjs
    if ($LASTEXITCODE -ne 0) { throw 'Classroom smoke failed.' }
}
catch {
    if (Test-Path $stderrLog) { Get-Content $stderrLog -Tail 120 }
    if (Test-Path $stdoutLog) { Get-Content $stdoutLog -Tail 120 }
    throw
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) { Stop-Process -Id $apiProcess.Id -ErrorAction SilentlyContinue }
    Remove-Item Env:BootstrapAdmin__Email -ErrorAction SilentlyContinue
    Remove-Item Env:BootstrapAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_SMOKE_ADMIN_EMAIL -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_SMOKE_ADMIN_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_SMOKE_BASE_URL -ErrorAction SilentlyContinue
    Remove-Item $stdoutLog, $stderrLog -ErrorAction SilentlyContinue
}
