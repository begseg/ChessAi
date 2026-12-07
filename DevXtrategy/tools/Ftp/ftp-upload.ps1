param(
  [string]$ConfigPath = "",
  [string]$SourcePath = "",
  [string[]]$ExcludeFileNames = @(
    "app_offline.htm",
    "appsettings.local.json",
    "appsettings.Development.json",
    "appsettings.Production.json",
    "appsettings.Prod.json",
    ".env"
  ),
  [string[]]$ExcludePathRegex = @(
    "(^|/)(ftp\..+\.json|.+\.user)$",
    "^logs/",
    "(^|/)\.ftp-deployment-manifest\.json$"
  ),
  [string]$RemoteManifestName = ".ftp-deployment-manifest.json",
  [ValidateRange(1, 32)]
  [int]$ThrottleLimit = 4,
  [switch]$ForceFullUpload,
  [switch]$NoAppOffline,
  [switch]$WhatIf
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($ConfigPath)) {
  $ConfigPath = Join-Path $PSScriptRoot "ftp.dev.json"
}

if ([string]::IsNullOrWhiteSpace($SourcePath)) {
  $SourcePath = Join-Path $PSScriptRoot "..\publish"
}

$ConfigPath = [System.IO.Path]::GetFullPath($ConfigPath)
$SourcePath = [System.IO.Path]::GetFullPath($SourcePath)

if (-not (Test-Path -LiteralPath $ConfigPath)) {
  throw "FTP config not found: $ConfigPath"
}

if (-not (Test-Path -LiteralPath $SourcePath)) {
  throw "Source path not found: $SourcePath"
}

$config = Get-Content -LiteralPath $ConfigPath -Raw | ConvertFrom-Json
if ([string]::IsNullOrWhiteSpace($config.Server) -or
    [string]::IsNullOrWhiteSpace($config.Username) -or
    [string]::IsNullOrWhiteSpace($config.Password)) {
  throw "FTP config must include Server, Username and Password."
}

$credentials = New-Object System.Net.NetworkCredential($config.Username, $config.Password)
$remoteRoot = if ([string]::IsNullOrWhiteSpace($config.RemotePath)) { "/" } else { [string]$config.RemotePath }
$remoteDirectoryCache = @{}
$ensuredRemoteDirectories = @{}
$skipUnchangedFiles = -not $ForceFullUpload
$remoteManifest = $null

function Get-RelativeUploadPath {
  param([System.IO.FileInfo]$File)
  return $File.FullName.Substring($SourcePath.TrimEnd("\").Length + 1).Replace("\", "/")
}

function Should-UploadFile {
  param([System.IO.FileInfo]$File)

  $relativePath = Get-RelativeUploadPath -File $File
  if ($File.Name -in $ExcludeFileNames) { return $false }

  foreach ($regex in $ExcludePathRegex) {
    if ($relativePath -match $regex) { return $false }
  }

  return $true
}

function Join-FtpPath {
  param([string]$Left, [string]$Right)

  $leftPart = $Left.TrimEnd("/")
  $rightPart = $Right.TrimStart("/")
  if ([string]::IsNullOrWhiteSpace($leftPart)) { return "/$rightPart" }
  if ([string]::IsNullOrWhiteSpace($rightPart)) { return $leftPart }
  return "$leftPart/$rightPart"
}

function New-FtpUri {
  param([string]$Path)

  $server = [string]$config.Server
  if ($server.StartsWith("ftp://", [StringComparison]::OrdinalIgnoreCase)) {
    $server = $server.Substring(6)
  }

  $server = $server.TrimEnd("/")
  $segments = $Path.TrimStart("/").Split("/", [System.StringSplitOptions]::RemoveEmptyEntries) |
    ForEach-Object { [System.Uri]::EscapeDataString($_) }

  if ($segments.Count -eq 0) { return [Uri]"ftp://$server/" }
  return [Uri]"ftp://$server/$($segments -join "/")"
}

function Invoke-FtpRequest {
  param(
    [string]$Path,
    [string]$Method,
    [byte[]]$Body = $null
  )

  $maxAttempts = 4
  for ($attempt = 1; $attempt -le $maxAttempts; $attempt++) {
    try {
      $request = [System.Net.FtpWebRequest]::Create((New-FtpUri $Path))
      $request.Method = $Method
      $request.Credentials = $credentials
      $request.EnableSsl = [bool]$config.EnableSsl
      $request.UseBinary = $true
      $request.UsePassive = $true
      $request.KeepAlive = $false
      $request.Timeout = 60000
      $request.ReadWriteTimeout = 60000

      if ($null -ne $Body) {
        $request.ContentLength = $Body.Length
        $stream = $request.GetRequestStream()
        try { $stream.Write($Body, 0, $Body.Length) }
        finally { $stream.Dispose() }
      }

      $response = $request.GetResponse()
      try { return $response.StatusDescription }
      finally { $response.Dispose() }
    }
    catch [System.Net.WebException] {
      $response = $_.Exception.Response
      $status = if ($null -ne $response) { [int]$response.StatusCode } else { 0 }
      if ($null -ne $response) { $response.Dispose() }
      if ($status -eq 550 -or $attempt -eq $maxAttempts) { throw }
      Write-Warning "FTP request failed for $Path ($Method), retry $attempt/${maxAttempts}: $($_.Exception.Message)"
      Start-Sleep -Seconds ([Math]::Min(2 * $attempt, 8))
    }
  }
}

function Invoke-FtpResponse {
  param([string]$Path, [string]$Method)

  $maxAttempts = 4
  for ($attempt = 1; $attempt -le $maxAttempts; $attempt++) {
    try {
      $request = [System.Net.FtpWebRequest]::Create((New-FtpUri $Path))
      $request.Method = $Method
      $request.Credentials = $credentials
      $request.EnableSsl = [bool]$config.EnableSsl
      $request.UseBinary = $true
      $request.UsePassive = $true
      $request.KeepAlive = $false
      $request.Timeout = 60000
      $request.ReadWriteTimeout = 60000
      return $request.GetResponse()
    }
    catch [System.Net.WebException] {
      $response = $_.Exception.Response
      $status = if ($null -ne $response) { [int]$response.StatusCode } else { 0 }
      if ($null -ne $response) { $response.Dispose() }
      if ($status -eq 550 -or $attempt -eq $maxAttempts) { throw }
      Write-Warning "FTP metadata request failed for $Path ($Method), retry $attempt/${maxAttempts}: $($_.Exception.Message)"
      Start-Sleep -Seconds ([Math]::Min(2 * $attempt, 8))
    }
  }
}

function Get-FtpTextResponse {
  param([string]$Path, [string]$Method)

  $response = Invoke-FtpResponse -Path $Path -Method $Method
  try {
    $reader = New-Object System.IO.StreamReader($response.GetResponseStream())
    try { return $reader.ReadToEnd() }
    finally { $reader.Dispose() }
  }
  finally { $response.Dispose() }
}

function Get-FileSha256 {
  param([System.IO.FileInfo]$File)
  return (Get-FileHash -LiteralPath $File.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Read-RemoteManifest {
  $manifestPath = Join-FtpPath $remoteRoot $RemoteManifestName
  try {
    $text = Get-FtpTextResponse -Path $manifestPath -Method ([System.Net.WebRequestMethods+Ftp]::DownloadFile)
    if ([string]::IsNullOrWhiteSpace($text)) { return $null }
    return $text | ConvertFrom-Json
  }
  catch [System.Net.WebException] {
    $response = $_.Exception.Response
    if ($null -eq $response) { throw }
    $status = [int]$response.StatusCode
    $response.Dispose()
    if ($status -eq 550) { return $null }
    throw
  }
}

function Parse-FtpListLine {
  param([string]$Line)

  if ($Line -match '^(?<date>\d{2}-\d{2}-\d{2})\s+(?<time>\d{2}:\d{2})(?<ampm>AM|PM)\s+(?<sizeOrDir><DIR>|\d+)\s+(?<name>.+)$') {
    $name = $Matches["name"].Trim()
    if ($name -in @(".", "..")) { return $null }

    $isDirectory = [string]::Equals($Matches["sizeOrDir"], "<DIR>", [System.StringComparison]::OrdinalIgnoreCase)
    $size = if ($isDirectory) { $null } else { [long]$Matches["sizeOrDir"] }
    $timestampText = "$($Matches["date"]) $($Matches["time"])$($Matches["ampm"])"
    $modified = [DateTime]::MinValue
    $parsed = [DateTime]::TryParseExact(
      $timestampText,
      "MM-dd-yy hh:mmtt",
      [System.Globalization.CultureInfo]::InvariantCulture,
      [System.Globalization.DateTimeStyles]::AssumeLocal,
      [ref]$modified)

    if (-not $parsed -or $modified.Year -lt 2000) { return $null }

    return [pscustomobject]@{
      Name = $name
      IsDirectory = $isDirectory
      Size = $size
      ModifiedUtc = $modified.ToUniversalTime()
    }
  }

  return $null
}

function Get-FtpDirectoryMetadata {
  param([string]$DirectoryPath)

  $cacheKey = if ([string]::IsNullOrWhiteSpace($DirectoryPath)) { "/" } else { $DirectoryPath }
  if ($remoteDirectoryCache.ContainsKey($cacheKey)) { return $remoteDirectoryCache[$cacheKey] }

  try {
    $listing = Get-FtpTextResponse -Path $cacheKey -Method ([System.Net.WebRequestMethods+Ftp]::ListDirectoryDetails)
    $items = @{}
    foreach ($line in ($listing -split "`r?`n")) {
      if ([string]::IsNullOrWhiteSpace($line)) { continue }
      $item = Parse-FtpListLine -Line $line
      if ($null -eq $item -or $item.IsDirectory) { continue }
      $items[$item.Name] = $item
    }

    $remoteDirectoryCache[$cacheKey] = $items
    return $items
  }
  catch {
    Write-Warning "Could not read FTP directory listing for $cacheKey. Falling back to file metadata requests. $($_.Exception.Message)"
    $remoteDirectoryCache[$cacheKey] = $null
    return $null
  }
}

function Get-FtpFileSize {
  param([string]$Path)

  try {
    $response = Invoke-FtpResponse -Path $Path -Method ([System.Net.WebRequestMethods+Ftp]::GetFileSize)
    try { return [long]$response.ContentLength }
    finally { $response.Dispose() }
  }
  catch [System.Net.WebException] {
    $response = $_.Exception.Response
    if ($null -eq $response) { throw }
    $status = [int]$response.StatusCode
    $response.Dispose()
    if ($status -eq 550) { return $null }
    throw
  }
}

function Get-FtpModifiedTimeUtc {
  param([string]$Path)

  try {
    $response = Invoke-FtpResponse -Path $Path -Method ([System.Net.WebRequestMethods+Ftp]::GetDateTimestamp)
    try {
      $modified = $response.LastModified
      if ($modified.Year -lt 2000) { return $null }
      return $modified.ToUniversalTime()
    }
    finally { $response.Dispose() }
  }
  catch [System.Net.WebException] {
    $response = $_.Exception.Response
    if ($null -eq $response) { throw }
    $status = [int]$response.StatusCode
    $response.Dispose()
    if ($status -eq 550) { return $null }
    throw
  }
}

function Get-RemoteFileMetadata {
  param([string]$RemotePath)

  $remoteDirectory = Split-Path $RemotePath -Parent
  $remoteDirectory = if ([string]::IsNullOrWhiteSpace($remoteDirectory)) { "/" } else { $remoteDirectory.Replace("\", "/") }
  $fileName = Split-Path $RemotePath -Leaf
  $directoryMetadata = Get-FtpDirectoryMetadata -DirectoryPath $remoteDirectory

  if ($null -ne $directoryMetadata -and $directoryMetadata.ContainsKey($fileName)) {
    return $directoryMetadata[$fileName]
  }

  $size = Get-FtpFileSize -Path $RemotePath
  if ($null -eq $size) { return $null }

  $modifiedUtc = Get-FtpModifiedTimeUtc -Path $RemotePath
  return [pscustomobject]@{
    Name = $fileName
    Size = $size
    ModifiedUtc = $modifiedUtc
  }
}

function Should-SkipUnchangedFile {
  param([System.IO.FileInfo]$File, [string]$RelativePath, [string]$Sha256)

  if ($ForceFullUpload -or $null -eq $remoteManifest -or $null -eq $remoteManifest.files) {
    return $false
  }

  $entry = $remoteManifest.files.PSObject.Properties[$RelativePath]
  if ($null -eq $entry) { return $false }
  return [long]$entry.Value.size -eq [long]$File.Length -and
    [string]$entry.Value.sha256 -eq $Sha256
}

function Write-PreparationProgress {
  param([string]$Phase, [int]$Current, [int]$Total)

  if ($Current -eq 1 -or $Current -eq $Total -or ($Current % 25) -eq 0) {
    $percent = if ($Total -gt 0) { [Math]::Floor(($Current * 100) / $Total) } else { 100 }
    Write-Host "Preparing [$Phase] $Current/$Total ($percent%)"
  }
}

function Ensure-FtpDirectory {
  param([string]$Path)

  $normalizedPath = if ([string]::IsNullOrWhiteSpace($Path)) { "/" } else { "/$($Path.Trim('/'))" }
  if ($ensuredRemoteDirectories.ContainsKey($normalizedPath)) { return }

  $pathParts = $normalizedPath.Trim("/").Split("/", [System.StringSplitOptions]::RemoveEmptyEntries)
  $current = ""
  foreach ($part in $pathParts) {
    $current = Join-FtpPath $current $part
    if ($ensuredRemoteDirectories.ContainsKey($current)) { continue }
    try { Invoke-FtpRequest -Path $current -Method ([System.Net.WebRequestMethods+Ftp]::MakeDirectory) | Out-Null }
    catch [System.Net.WebException] {
      $response = $_.Exception.Response
      if ($null -eq $response) { throw }
      $status = [int]$response.StatusCode
      $response.Dispose()
      if ($status -ne 550) { throw }
    }
    $ensuredRemoteDirectories[$current] = $true
  }
  $ensuredRemoteDirectories[$normalizedPath] = $true
}

function Remove-FtpFileIfExists {
  param([string]$Path)

  try {
    Invoke-FtpRequest -Path $Path -Method ([System.Net.WebRequestMethods+Ftp]::DeleteFile) | Out-Null
    Write-Host "Removed $Path"
  }
  catch [System.Net.WebException] {
    $response = $_.Exception.Response
    if ($null -eq $response) { throw }
    $status = [int]$response.StatusCode
    $response.Dispose()
    if ($status -ne 550) { throw }
  }
}

$uploadWorker = {
  param(
    [string]$FilePath,
    [string]$RemoteFilePath,
    [string]$Server,
    [string]$Username,
    [string]$Password,
    [bool]$EnableSsl
  )

  $ErrorActionPreference = "Stop"
  $credentials = New-Object System.Net.NetworkCredential($Username, $Password)

  function New-FtpUri {
    param([string]$Path)
    $serverPart = $Server
    if ($serverPart.StartsWith("ftp://", [StringComparison]::OrdinalIgnoreCase)) { $serverPart = $serverPart.Substring(6) }
    $serverPart = $serverPart.TrimEnd("/")
    $segments = $Path.TrimStart("/").Split("/", [System.StringSplitOptions]::RemoveEmptyEntries) | ForEach-Object { [Uri]::EscapeDataString($_) }
    if ($segments.Count -eq 0) { return [Uri]"ftp://$serverPart/" }
    return [Uri]"ftp://$serverPart/$($segments -join "/")"
  }

  function Send-File {
    $maxAttempts = 4
    for ($attempt = 1; $attempt -le $maxAttempts; $attempt++) {
      try {
        $file = Get-Item -LiteralPath $FilePath
        $request = [System.Net.FtpWebRequest]::Create((New-FtpUri $RemoteFilePath))
        $request.Method = [System.Net.WebRequestMethods+Ftp]::UploadFile
        $request.Credentials = $credentials
        $request.EnableSsl = $EnableSsl
        $request.UseBinary = $true
        $request.UsePassive = $true
        $request.KeepAlive = $false
        $request.Timeout = 60000
        $request.ReadWriteTimeout = 60000
        $request.ContentLength = $file.Length
        $requestStream = $request.GetRequestStream()
        $fileStream = [System.IO.File]::OpenRead($FilePath)
        try {
          $buffer = New-Object byte[] (1024 * 1024)
          while (($read = $fileStream.Read($buffer, 0, $buffer.Length)) -gt 0) { $requestStream.Write($buffer, 0, $read) }
        }
        finally {
          $fileStream.Dispose()
          $requestStream.Dispose()
        }
        $response = $request.GetResponse()
        $response.Dispose()
        return
      }
      catch {
        if ($attempt -eq $maxAttempts) { throw }
        Start-Sleep -Seconds ([Math]::Min(2 * $attempt, 8))
      }
    }
  }

  try {
    Send-File
    [pscustomobject]@{ Success = $true; FilePath = $FilePath; Error = $null }
  }
  catch {
    [pscustomobject]@{ Success = $false; FilePath = $FilePath; Error = $_.Exception.Message }
  }
}

function Start-UploadJob {
  param([object[]]$ArgumentList)
  if ($null -ne (Get-Command Start-ThreadJob -ErrorAction SilentlyContinue)) {
    return Start-ThreadJob -ScriptBlock $uploadWorker -ArgumentList $ArgumentList
  }
  return Start-Job -ScriptBlock $uploadWorker -ArgumentList $ArgumentList
}

function Complete-UploadJob {
  param([System.Management.Automation.Job]$Job)
  Wait-Job -Job $Job | Out-Null
  $result = @(Receive-Job -Job $Job)
  $state = $Job.State
  Remove-Job -Job $Job -Force
  if ($state -ne "Completed" -or $result.Count -ne 1 -or -not $result[0].Success) {
    $errorMessage = if ($result.Count -gt 0) { $result[0].Error } else { "Job ended in state '$state'." }
    throw "FTP upload failed: $errorMessage"
  }
  return $result[0]
}

Ensure-FtpDirectory -Path $remoteRoot
$remoteManifest = Read-RemoteManifest
if ($null -eq $remoteManifest) {
  Write-Host "No remote deployment manifest found; this initial publish will upload all selected files."
}

$preparationStartedAt = Get-Date
$scanStartedAt = Get-Date
Write-Host "Preparing [1/4] Scanning source files..."
$allFiles = @()
$scannedFileCount = 0
Get-ChildItem -LiteralPath $SourcePath -Recurse -File | ForEach-Object {
  $allFiles += $_
  $scannedFileCount++
  if ($scannedFileCount -eq 1 -or ($scannedFileCount % 100) -eq 0) {
    Write-Host "Preparing [scan] $scannedFileCount file(s) discovered"
  }
}
$files = @($allFiles | Where-Object { Should-UploadFile -File $_ })
$scanElapsed = (Get-Date) - $scanStartedAt
Write-Host "Preparing [1/4] Scan complete: $($allFiles.Count) file(s) found, $($files.Count) selected ($([Math]::Round($scanElapsed.TotalSeconds, 2))s)."
$excludedCount = $allFiles.Count - $files.Count
if ($excludedCount -gt 0) { Write-Host "Excluded $excludedCount files by name/path rules." }
if ($ForceFullUpload) { Write-Host "ForceFullUpload enabled: uploading every selected file." }

$hashStartedAt = Get-Date
Write-Host "Preparing [2/4] Calculating SHA256 hashes..."
$filePlans = @()
$hashIndex = 0
foreach ($file in $files) {
  $hashIndex++
  $relativePath = Get-RelativeUploadPath -File $file
  $filePlans += [pscustomobject]@{
    File = $file
    RelativePath = $relativePath
    RemoteFilePath = Join-FtpPath $remoteRoot $relativePath
    Sha256 = Get-FileSha256 -File $file
  }
  Write-PreparationProgress -Phase "2/4 hash" -Current $hashIndex -Total $files.Count
}
$hashElapsed = (Get-Date) - $hashStartedAt
Write-Host "Preparing [2/4] Hashing complete ($([Math]::Round($hashElapsed.TotalSeconds, 2))s)."

$comparisonStartedAt = Get-Date
Write-Host "Preparing [3/4] Comparing hashes with remote manifest..."
$comparisonIndex = 0
foreach ($plan in $filePlans) {
  $comparisonIndex++
  $plan | Add-Member -NotePropertyName IsUnchanged -NotePropertyValue ($skipUnchangedFiles -and (Should-SkipUnchangedFile -File $plan.File -RelativePath $plan.RelativePath -Sha256 $plan.Sha256))
  Write-PreparationProgress -Phase "3/4 compare" -Current $comparisonIndex -Total $filePlans.Count
}
$comparisonElapsed = (Get-Date) - $comparisonStartedAt
Write-Host "Preparing [3/4] Comparison complete ($([Math]::Round($comparisonElapsed.TotalSeconds, 2))s)."

$appOfflinePath = Join-FtpPath $remoteRoot "app_offline.htm"
$appOfflineTemplatePath = Join-Path $PSScriptRoot "app_offline.htm"
$appOfflineBody = if (Test-Path $appOfflineTemplatePath) {
  [System.IO.File]::ReadAllBytes($appOfflineTemplatePath)
} else {
  [System.Text.Encoding]::UTF8.GetBytes("Application temporarily offline for deployment.")
}

$uploadCompleted = $false
$appOfflineUploaded = $false
$unchangedSkippedCount = 0
$uploadedCount = 0
$manifestEntries = [ordered]@{}
$uploadQueue = @()
$activeJobs = @()
$completedUploadCount = 0

try {
  $queueStartedAt = Get-Date
  Write-Host "Preparing [4/4] Building upload queue..."
  $queueIndex = 0
  foreach ($plan in $filePlans) {
    $queueIndex++
    $file = $plan.File
    $remoteDirectory = Split-Path $plan.RemoteFilePath -Parent

    $manifestEntries[$plan.RelativePath] = [ordered]@{
      size = [long]$file.Length
      sha256 = $plan.Sha256
      modifiedUtc = $file.LastWriteTimeUtc.ToString("O")
    }

    if ($plan.IsUnchanged) {
      $unchangedSkippedCount++
      Write-Host "Skipped unchanged $($plan.RelativePath)"
      Write-PreparationProgress -Phase "4/4 queue" -Current $queueIndex -Total $filePlans.Count
      continue
    }

    $uploadQueue += [pscustomobject]@{ File = $file; RelativePath = $plan.RelativePath; RemoteFilePath = $plan.RemoteFilePath }
    Write-PreparationProgress -Phase "4/4 queue" -Current $queueIndex -Total $filePlans.Count
  }

  $uniqueRemoteDirectories = @($uploadQueue |
    ForEach-Object { Split-Path $_.RemoteFilePath -Parent } |
    Where-Object { -not [string]::IsNullOrWhiteSpace($_) } |
    ForEach-Object { $_.Replace("\", "/") } |
    Sort-Object -Unique)
  if ($uniqueRemoteDirectories.Count -gt 0) {
    Write-Host "Preparing [4/4] Ensuring $($uniqueRemoteDirectories.Count) unique remote director(ies)..."
    $directoryIndex = 0
    foreach ($remoteDirectory in $uniqueRemoteDirectories) {
      $directoryIndex++
      Ensure-FtpDirectory -Path $remoteDirectory
      Write-PreparationProgress -Phase "4/4 directories" -Current $directoryIndex -Total $uniqueRemoteDirectories.Count
    }
  }

  $queueElapsed = (Get-Date) - $queueStartedAt
  $preparationElapsed = (Get-Date) - $preparationStartedAt
  Write-Host "Preparation complete: $($uploadQueue.Count) changed, $unchangedSkippedCount unchanged, $($uniqueRemoteDirectories.Count) unique directory(ies), scan $([Math]::Round($scanElapsed.TotalSeconds, 2))s, hash $([Math]::Round($hashElapsed.TotalSeconds, 2))s, compare $([Math]::Round($comparisonElapsed.TotalSeconds, 2))s, queue/directories $([Math]::Round($queueElapsed.TotalSeconds, 2))s, total $([Math]::Round($preparationElapsed.TotalSeconds, 2))s."

  if ($uploadQueue.Count -gt 0 -and -not $NoAppOffline) {
    if (-not $WhatIf) {
      Invoke-FtpRequest -Path $appOfflinePath -Method ([System.Net.WebRequestMethods+Ftp]::UploadFile) -Body $appOfflineBody | Out-Null
      Start-Sleep -Seconds 3
    }
    $appOfflineUploaded = $true
    Write-Host "Uploaded app_offline.htm"
  }

  if ($WhatIf) {
    $previewIndex = 0
    foreach ($upload in $uploadQueue) {
      $previewIndex++
      Write-Host "Would upload [$previewIndex/$($uploadQueue.Count)] $($upload.RelativePath)"
    }
    $uploadedCount = $uploadQueue.Count
  }
  else {
    if ($uploadQueue.Count -gt 0) {
      Write-Host "Uploading $($uploadQueue.Count) changed file(s) with throttle $ThrottleLimit."
    }

    $startedUploadCount = 0
    foreach ($upload in $uploadQueue) {
      $startedUploadCount++
      Write-Host "Started [$startedUploadCount/$($uploadQueue.Count)] $($upload.RelativePath) (active $($activeJobs.Count + 1)/$ThrottleLimit)"
      $activeJobs += Start-UploadJob -ArgumentList @(
        $upload.File.FullName,
        $upload.RemoteFilePath,
        [string]$config.Server,
        [string]$config.Username,
        [string]$config.Password,
        [bool]$config.EnableSsl
      )

      if ($activeJobs.Count -ge $ThrottleLimit) {
        $completed = Wait-Job -Job $activeJobs -Any
        $result = Complete-UploadJob -Job $completed
        $activeJobs = @($activeJobs | Where-Object { $_.Id -ne $completed.Id })
        $uploadedCount++
        $completedUploadCount++
        $percent = [Math]::Floor(($completedUploadCount * 100) / $uploadQueue.Count)
        Write-Host "Completed [$completedUploadCount/$($uploadQueue.Count)] $([IO.Path]::GetFileName($result.FilePath)) ($percent%, active $($activeJobs.Count)/$ThrottleLimit)"
      }
    }

    while ($activeJobs.Count -gt 0) {
      $completed = Wait-Job -Job $activeJobs -Any
      $result = Complete-UploadJob -Job $completed
      $activeJobs = @($activeJobs | Where-Object { $_.Id -ne $completed.Id })
      $uploadedCount++
      $completedUploadCount++
      $percent = [Math]::Floor(($completedUploadCount * 100) / $uploadQueue.Count)
      Write-Host "Completed [$completedUploadCount/$($uploadQueue.Count)] $([IO.Path]::GetFileName($result.FilePath)) ($percent%, active $($activeJobs.Count)/$ThrottleLimit)"
    }
  }

  $uploadCompleted = $true
}
catch {
  foreach ($job in $activeJobs) {
    if ($job.State -eq "Running") { Stop-Job -Job $job | Out-Null }
    Remove-Job -Job $job -Force -ErrorAction SilentlyContinue
  }
  throw
}
finally {
  if ($uploadCompleted -and $appOfflineUploaded -and -not $WhatIf) {
    Remove-FtpFileIfExists -Path $appOfflinePath
  }
}

if ($uploadCompleted -and -not $WhatIf) {
  $deploymentManifest = [ordered]@{
    name = "FtpDeployment"
    publishedAtUtc = (Get-Date).ToUniversalTime().ToString("O")
    files = $manifestEntries
  }
  $manifestPath = Join-FtpPath $remoteRoot $RemoteManifestName
  Invoke-FtpRequest -Path $manifestPath -Method ([System.Net.WebRequestMethods+Ftp]::UploadFile) -Body ([System.Text.Encoding]::UTF8.GetBytes(($deploymentManifest | ConvertTo-Json -Depth 5))) | Out-Null
  Write-Host "Uploaded $RemoteManifestName"
}

Write-Host "FTP upload complete: $uploadedCount uploaded, $unchangedSkippedCount unchanged skipped, $excludedCount excluded, throttle $ThrottleLimit."
