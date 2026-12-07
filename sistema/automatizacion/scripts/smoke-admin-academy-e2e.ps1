[CmdletBinding()]
param(
    [ValidateRange(1024, 65535)]
    [int]$Port = 5085,
    [string]$BrowserChannel = 'chrome',
    [string]$Grep = '',
    [string]$ApiAssemblyPath = ''
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$listener = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
if ($null -ne $listener) { throw "The isolated smoke port $Port is already in use." }

$randomBytes = [byte[]]::new(18)
$randomGenerator = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try { $randomGenerator.GetBytes($randomBytes) } finally { $randomGenerator.Dispose() }
$suffix = [Guid]::NewGuid().ToString('N')
$baseUrl = "http://127.0.0.1:$Port"
$apiProcess = $null
$env:BootstrapAdmin__Email = "smoke-academy-admin-$suffix@local.test"
$env:BootstrapAdmin__Password = "Aa1!$([Convert]::ToBase64String($randomBytes).TrimEnd('=').Replace('+', 'A').Replace('/', 'B'))"
$env:BootstrapAdmin__DisplayName = 'Administrador E2E Academia'
$env:CHESS_E2E_ADMIN_EMAIL = $env:BootstrapAdmin__Email
$env:CHESS_E2E_ADMIN_PASSWORD = $env:BootstrapAdmin__Password
$env:CHESS_E2E_BASE_URL = $baseUrl
$env:CHESS_E2E_BROWSER_CHANNEL = $BrowserChannel
$logStem = Join-Path $env:TEMP "chess-admin-academy-e2e-$suffix"
$stdoutLog = "$logStem.out"
$stderrLog = "$logStem.err"

try {
    $apiArguments = "run --no-build --project server/Chess.Api/Chess.Api.csproj -- --urls $baseUrl"
    if (-not [string]::IsNullOrWhiteSpace($ApiAssemblyPath)) {
        $resolvedAssembly = [System.IO.Path]::GetFullPath((Join-Path $projectRoot $ApiAssemblyPath))
        if (-not $resolvedAssembly.EndsWith('.dll', [System.StringComparison]::OrdinalIgnoreCase) -or -not (Test-Path -LiteralPath $resolvedAssembly -PathType Leaf)) { throw 'The isolated API assembly path is invalid.' }
        $apiArguments = "`"$resolvedAssembly`" --urls $baseUrl"
    }
    $apiProcess = Start-Process -FilePath dotnet -ArgumentList $apiArguments -WorkingDirectory $projectRoot -WindowStyle Hidden -RedirectStandardOutput $stdoutLog -RedirectStandardError $stderrLog -PassThru
    $ready = $false
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        try {
            $response = Invoke-WebRequest -UseBasicParsing -Uri "$baseUrl/health/ready" -TimeoutSec 2
            if ($response.StatusCode -eq 200) { $ready = $true; break }
        } catch {}
        Start-Sleep -Milliseconds 500
    }
    if (-not $ready) { throw 'Local API did not become ready.' }
    Push-Location (Join-Path $projectRoot 'apps/chess-web')
    try {
        $playwrightArguments = @('run', 'test:e2e', '--', 'e2e/admin-academy.spec.ts')
        if (-not [string]::IsNullOrWhiteSpace($Grep)) { $playwrightArguments += @('--grep', $Grep) }
        npm @playwrightArguments
        if ($LASTEXITCODE -ne 0) { throw "The academy E2E smoke failed with code $LASTEXITCODE." }
    }
    finally { Pop-Location }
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
    Remove-Item Env:BootstrapAdmin__DisplayName -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_E2E_ADMIN_EMAIL -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_E2E_ADMIN_PASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_E2E_BASE_URL -ErrorAction SilentlyContinue
    Remove-Item Env:CHESS_E2E_BROWSER_CHANNEL -ErrorAction SilentlyContinue
    Remove-Item $stdoutLog, $stderrLog -ErrorAction SilentlyContinue
}
