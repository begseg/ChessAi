[CmdletBinding()]
param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 5084
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$outputRoot = Join-Path $projectRoot '.test-bin'
$apiOutput = Join-Path $outputRoot 'Debug\net10.0'
$apiDll = Join-Path $apiOutput 'Chess.Api.dll'
$baseUrl = "http://127.0.0.1:$Port"
$listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
if ($null -ne $listener) { throw "The isolated smoke port $Port is already in use." }

$randomBytes = [byte[]]::new(18)
[System.Security.Cryptography.RandomNumberGenerator]::Fill($randomBytes)
$suffix = [Guid]::NewGuid().ToString('N')
$environmentBefore = $env:ASPNETCORE_ENVIRONMENT
$apiProcess = $null
$stdoutLog = Join-Path $env:TEMP "chess-operational-metrics-$suffix.out"
$stderrLog = Join-Path $env:TEMP "chess-operational-metrics-$suffix.err"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:BootstrapAdmin__Email = "smoke-metrics-admin-$suffix@local.test"
$env:BootstrapAdmin__Password = "Aa1!$([Convert]::ToBase64String($randomBytes).TrimEnd('=').Replace('+', 'A').Replace('/', 'B'))"

try {
    dotnet build server/Chess.Api/Chess.Api.csproj --no-restore --disable-build-servers -m:1 -p:UseSharedCompilation=false -p:BaseOutputPath="$outputRoot\"
    if ($LASTEXITCODE -ne 0) { throw 'The isolated API build failed.' }

    $apiProcess = Start-Process -FilePath dotnet -ArgumentList "`"$apiDll`" --urls $baseUrl" -WorkingDirectory $apiOutput -WindowStyle Hidden -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog -PassThru
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try { if ((Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/health/ready" -TimeoutSec 2).StatusCode -eq 200) { $ready = $true; break } } catch {}
        Start-Sleep -Milliseconds 500
    }
    if (-not $ready) { throw 'The isolated API did not become ready.' }

    $login = $null
    for ($attempt = 0; $attempt -lt 20; $attempt++) {
        try {
            $login = Invoke-RestMethod -Method Post -Uri "$baseUrl/api/v1/auth/login" -ContentType 'application/json' -Body (@{ email = $env:BootstrapAdmin__Email; password = $env:BootstrapAdmin__Password } | ConvertTo-Json)
            break
        } catch { Start-Sleep -Milliseconds 250 }
    }
    if ($null -eq $login) { throw 'The temporary bootstrap administrator could not authenticate.' }

    $probe = [Guid]::NewGuid().ToString('N')
    Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/api/v1/public/bootstrap?ignored=$probe" -TimeoutSec 10 | Out-Null
    $headers = @{ Authorization = "Bearer $($login.accessToken)" }
    $metrics = Invoke-RestMethod -Uri "$baseUrl/api/v1/admin/operations/metrics" -Headers $headers -TimeoutSec 10
    if ($metrics.totalRequests -lt 2) { throw 'The metrics snapshot did not include completed requests.' }
    if ($metrics.buckets | Where-Object { $_.route -match [regex]::Escape($probe) -or $_.route -match '\?' }) { throw 'The metrics snapshot exposed a variable path or query string.' }
    $bootstrap = $metrics.buckets | Where-Object { $_.method -eq 'GET' -and $_.route -eq 'api/v1/public/bootstrap' -and $_.statusCode -eq 200 } | Select-Object -First 1
    if ($null -eq $bootstrap) { throw 'The metrics snapshot omitted the bounded public route template.' }
    [pscustomobject]@{ totalRequests = $metrics.totalRequests; serverErrors = $metrics.serverErrors; bootstrapRoute = $bootstrap.route; bootstrapCount = $bootstrap.count } | ConvertTo-Json -Compress
}
catch {
    if (Test-Path $stderrLog) { Get-Content $stderrLog -Tail 120 }
    if (Test-Path $stdoutLog) { Get-Content $stdoutLog -Tail 120 }
    throw
}
finally {
    if ($null -ne $apiProcess -and -not $apiProcess.HasExited) { Stop-Process -Id $apiProcess.Id -ErrorAction SilentlyContinue }
    $env:ASPNETCORE_ENVIRONMENT = $environmentBefore
    Remove-Item Env:BootstrapAdmin__Email -ErrorAction SilentlyContinue
    Remove-Item Env:BootstrapAdmin__Password -ErrorAction SilentlyContinue
    Remove-Item $stdoutLog, $stderrLog -ErrorAction SilentlyContinue
}
