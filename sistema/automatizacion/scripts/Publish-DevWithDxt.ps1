[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$ArtifactPath,
    [ValidateNotNullOrEmpty()][string]$DeploymentId = ("dev-" + [Guid]::NewGuid().ToString('N')),
    [ValidateRange(1, 8)][int]$ThrottleLimit = 4
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$projectRoot = Split-Path -Parent $PSScriptRoot
$artifact = [IO.Path]::GetFullPath($ArtifactPath)
$ftpConfig = $env:CHESSAI_DEV_FTP_CONFIG
$connectionString = $env:CHESSAI_DEV_DB_CONNECTION
if ([string]::IsNullOrWhiteSpace($ftpConfig) -or -not (Test-Path -LiteralPath $ftpConfig -PathType Leaf)) {
    throw 'Set CHESSAI_DEV_FTP_CONFIG to the ignored DEV FTP JSON configuration.'
}
if ([string]::IsNullOrWhiteSpace($connectionString)) {
    throw 'Set CHESSAI_DEV_DB_CONNECTION before publishing DEV.'
}

& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Test-LocalArtifact.ps1') -ArtifactPath $artifact
if ($LASTEXITCODE -ne 0) { throw 'Artifact validation failed.' }

# Schema first: this script rejects a connection to any database other than DEV.
& pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Prepare-DevDatabaseMigration.ps1') -Apply
if ($LASTEXITCODE -ne 0) { throw 'DEV database migration failed.' }

& pwsh -NoProfile -File (Join-Path $projectRoot 'DevXtrategy\tools\Ftp\ftp-upload.ps1') `
    -ConfigPath $ftpConfig `
    -SourcePath $artifact `
    -ThrottleLimit $ThrottleLimit
if ($LASTEXITCODE -ne 0) { throw 'DXT FTP publication failed.' }

$previousDeploymentConnection = $env:CHESSAI_DEPLOY_DB_CONNECTION
try {
    $env:CHESSAI_DEPLOY_DB_CONNECTION = $connectionString
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Record-DatabaseDeployment.ps1') `
        -ArtifactPath $artifact `
        -EnvironmentName dev `
        -DeploymentId $DeploymentId `
        -HealthUrl 'https://chessai.desa.evolverapps.com/health/ready'
    if ($LASTEXITCODE -ne 0) { throw 'DEV deployment verification/history record failed.' }
}
finally {
    $env:CHESSAI_DEPLOY_DB_CONNECTION = $previousDeploymentConnection
}
