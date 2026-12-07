param(
    [Parameter(Mandatory = $true)][string]$LegacyFtpHost,
    [Parameter(Mandatory = $true)][string]$LegacyFtpUser,
    [Parameter(Mandatory = $true)][string]$LegacyFtpPassword,
    [string]$AssetsRoot = (Join-Path $PSScriptRoot '..\sistema\codigo\aplicaciones\apps\chess-web\public\assets\chess\legacy'),
    [ValidateRange(1, 16)][int]$ThrottleLimit = 8
)

$ErrorActionPreference = 'Stop'
$resolvedRoot = (Resolve-Path -LiteralPath $AssetsRoot).Path
$repositoryRoot = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (-not $resolvedRoot.StartsWith($repositoryRoot, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The appearance asset root must remain inside the ChessAI repository.'
}

function Test-ImageHeader([string]$Path) {
    $header = [byte[]]::new(12)
    $stream = [IO.File]::OpenRead($Path)
    try { $read = $stream.Read($header, 0, $header.Length) }
    finally { $stream.Dispose() }
    $png = $read -ge 8 -and $header[0] -eq 0x89 -and $header[1] -eq 0x50 -and $header[2] -eq 0x4e -and $header[3] -eq 0x47
    $jpeg = $read -ge 2 -and $header[0] -eq 0xff -and $header[1] -eq 0xd8
    $webp = $read -ge 12 -and [Text.Encoding]::ASCII.GetString($header, 0, 4) -eq 'RIFF' -and [Text.Encoding]::ASCII.GetString($header, 8, 4) -eq 'WEBP'
    return $png -or $jpeg -or $webp
}

Get-ChildItem -LiteralPath $resolvedRoot -Recurse -File -Filter '*.download' | ForEach-Object {
    Remove-Item -LiteralPath $_.FullName -Force
}
$invalidAssets = @(Get-ChildItem -LiteralPath $resolvedRoot -Recurse -File | Where-Object { -not (Test-ImageHeader $_.FullName) })
Write-Output "Repairing $($invalidAssets.Count) invalid legacy appearance assets."

$results = $invalidAssets | ForEach-Object -ThrottleLimit $ThrottleLimit -Parallel {
    $file = $_
    $prefix = switch ($file.Directory.Name) {
        'boards' { 'TABTablero_ImagenFondo_' }
        'borders' { 'TABBorde_Imagen_' }
        'pieces' { 'TABPieza_Imagen_' }
        default { throw "Unsupported appearance category: $($file.Directory.Name)" }
    }
    $remoteName = $prefix + $file.Name
    $temporary = $file.FullName + '.download'
    try {
        $uri = "ftp://$($using:LegacyFtpHost)/Files/Images/$([Uri]::EscapeDataString($remoteName))"
        $request = [Net.FtpWebRequest]::Create($uri)
        $request.Method = [Net.WebRequestMethods+Ftp]::DownloadFile
        $request.Credentials = [Net.NetworkCredential]::new($using:LegacyFtpUser, $using:LegacyFtpPassword)
        $request.EnableSsl = $false
        $request.UsePassive = $true
        $request.KeepAlive = $false
        $request.Timeout = 120000
        $response = $request.GetResponse()
        try {
            $output = [IO.File]::Create($temporary)
            try { $response.GetResponseStream().CopyTo($output) }
            finally { $output.Dispose() }
        }
        finally { $response.Dispose() }

        $header = [byte[]]::new(12)
        $input = [IO.File]::OpenRead($temporary)
        try { $read = $input.Read($header, 0, $header.Length) }
        finally { $input.Dispose() }
        $png = $read -ge 8 -and $header[0] -eq 0x89 -and $header[1] -eq 0x50 -and $header[2] -eq 0x4e -and $header[3] -eq 0x47
        $jpeg = $read -ge 2 -and $header[0] -eq 0xff -and $header[1] -eq 0xd8
        $webp = $read -ge 12 -and [Text.Encoding]::ASCII.GetString($header, 0, 4) -eq 'RIFF' -and [Text.Encoding]::ASCII.GetString($header, 8, 4) -eq 'WEBP'
        if (-not ($png -or $jpeg -or $webp)) { throw 'The downloaded resource is not a supported image.' }

        Move-Item -LiteralPath $temporary -Destination $file.FullName -Force
        [pscustomobject]@{ Ok = $true; File = $file.Name }
    }
    catch {
        if (Test-Path -LiteralPath $temporary) { Remove-Item -LiteralPath $temporary -Force }
        [pscustomobject]@{ Ok = $false; File = $file.Name; Error = $_.Exception.Message }
    }
}

$failed = @($results | Where-Object { -not $_.Ok })
$repaired = @($results | Where-Object Ok).Count
Write-Output "Repaired=$repaired Failed=$($failed.Count)"
if ($failed.Count -gt 0) {
    $failed | Select-Object -First 20 | Format-Table -AutoSize
    exit 1
}
