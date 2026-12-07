[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$ArtifactPath,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$RemotePath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# Secrets are deliberately supplied only by the calling process environment.
$ftpHost = $env:CHESSAI_DEV_FTP_HOST
$ftpUser = $env:CHESSAI_DEV_FTP_USER
$ftpPassword = $env:CHESSAI_DEV_FTP_PASSWORD
if ([string]::IsNullOrWhiteSpace($ftpHost) -or [string]::IsNullOrWhiteSpace($ftpUser) -or [string]::IsNullOrWhiteSpace($ftpPassword)) {
    throw 'Set CHESSAI_DEV_FTP_HOST, CHESSAI_DEV_FTP_USER and CHESSAI_DEV_FTP_PASSWORD before publishing.'
}

$root = Split-Path -Parent $PSScriptRoot
$artifact = [IO.Path]::GetFullPath($ArtifactPath)
& pwsh -File (Join-Path $PSScriptRoot 'Test-LocalArtifact.ps1') -ArtifactPath $artifact
if ($LASTEXITCODE -ne 0) { throw 'Artifact validation failed.' }

$normalizedRemote = $RemotePath.Trim('/').Trim()
function New-FtpUri([string]$relativePath) {
    $parts = @($normalizedRemote, ($relativePath -replace '\\','/')) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }
    return [Uri]("ftp://{0}/{1}" -f $ftpHost, ($parts -join '/'))
}

function Ensure-FtpDirectory([string]$relativeDirectory) {
    if ([string]::IsNullOrWhiteSpace($relativeDirectory)) { return }
    $request = [Net.FtpWebRequest]::Create((New-FtpUri $relativeDirectory))
    $request.Method = [Net.WebRequestMethods+Ftp]::MakeDirectory
    $request.Credentials = [Net.NetworkCredential]::new($ftpUser, $ftpPassword)
    $request.UsePassive = $true; $request.UseBinary = $true; $request.KeepAlive = $false
    try { $response = $request.GetResponse(); $response.Dispose() }
    catch [System.Net.WebException] {
        $check = [Net.FtpWebRequest]::Create((New-FtpUri $relativeDirectory))
        $check.Method = [Net.WebRequestMethods+Ftp]::ListDirectory
        $check.Credentials = [Net.NetworkCredential]::new($ftpUser, $ftpPassword)
        $check.UsePassive = $true; $check.KeepAlive = $false
        $response = $check.GetResponse(); $response.Dispose()
    }
}

$files = @(Get-ChildItem -LiteralPath $artifact -Recurse -File | Where-Object { $_.Name -ne 'artifact-manifest.json' })
foreach ($file in $files) {
    $relative = $file.FullName.Substring($artifact.Length).TrimStart('\','/') -replace '\\','/'
    $directory = [IO.Path]::GetDirectoryName($relative) -replace '\\','/'
    if (-not [string]::IsNullOrWhiteSpace($directory)) {
        $segments = $directory.Split('/', [StringSplitOptions]::RemoveEmptyEntries)
        for ($index = 0; $index -lt $segments.Length; $index++) { Ensure-FtpDirectory ($segments[0..$index] -join '/') }
    }
    $request = [Net.FtpWebRequest]::Create((New-FtpUri $relative))
    $request.Method = [Net.WebRequestMethods+Ftp]::UploadFile
    $request.Credentials = [Net.NetworkCredential]::new($ftpUser, $ftpPassword)
    $request.UsePassive = $true; $request.UseBinary = $true; $request.KeepAlive = $false
    $bytes = [IO.File]::ReadAllBytes($file.FullName)
    $request.ContentLength = $bytes.Length
    $stream = $request.GetRequestStream(); $stream.Write($bytes, 0, $bytes.Length); $stream.Dispose()
    $response = $request.GetResponse(); $response.Dispose()
}

Write-Output "DEV FTP publish complete: $($files.Count) artifact files uploaded."
