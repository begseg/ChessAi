[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$OutputPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$projectRoot = Split-Path -Parent $PSScriptRoot
$connectionString = $env:CHESSAI_DEV_DB_CONNECTION
$jwtSigningKey = $env:CHESSAI_DEV_JWT_SIGNING_KEY
$googleClientId = $env:CHESSAI_DEV_GOOGLE_CLIENT_ID
$googleClientSecret = $env:CHESSAI_DEV_GOOGLE_CLIENT_SECRET
if ([string]::IsNullOrWhiteSpace($connectionString)) { throw 'Set CHESSAI_DEV_DB_CONNECTION before creating a DEV artifact.' }
if ([string]::IsNullOrWhiteSpace($jwtSigningKey) -or [Text.Encoding]::UTF8.GetByteCount($jwtSigningKey) -lt 32) {
    throw 'Set CHESSAI_DEV_JWT_SIGNING_KEY to a non-empty value of at least 32 bytes.'
}
if ([string]::IsNullOrWhiteSpace($googleClientId) -xor [string]::IsNullOrWhiteSpace($googleClientSecret)) {
    throw 'Set both CHESSAI_DEV_GOOGLE_CLIENT_ID and CHESSAI_DEV_GOOGLE_CLIENT_SECRET, or leave both unset.'
}

$artifact = [IO.Path]::GetFullPath($OutputPath)
if (Test-Path -LiteralPath $artifact) {
    if (@(Get-ChildItem -LiteralPath $artifact -Force).Count -gt 0) { throw "Artifact output directory must be empty: $artifact" }
}
else { New-Item -ItemType Directory -Path $artifact -Force | Out-Null }

$webProject = Join-Path $projectRoot 'apps\chess-web'
$apiProject = Join-Path $projectRoot 'server\Chess.Api\Chess.Api.csproj'
$webRootSource = Join-Path $projectRoot 'server\Chess.Api\wwwroot'
$scratch = Join-Path $env:TEMP ('ChessAI-dev-publish-seed-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null

try {
    & npm.cmd --prefix $webProject run build
    if ($LASTEXITCODE -ne 0) { throw 'Frontend build failed.' }

    & dotnet publish $apiProject --configuration Release --no-restore --output $scratch -p:UseAppHost=false
    if ($LASTEXITCODE -ne 0) { throw 'API publish failed.' }

    # Vite writes its current bundle to the API webroot. The Vite cleanup plugin removes
    # only old hashed root asset files and preserves managed subdirectories.
    # `tmp` is diagnostic/build residue; it is never application runtime content.
    Get-ChildItem -LiteralPath $scratch -Force | Where-Object { $_.Name -notin @('wwwroot', 'tmp') } |
        ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $artifact -Recurse -Force }
    $artifactWebRoot = Join-Path $artifact 'wwwroot'
    New-Item -ItemType Directory -Path $artifactWebRoot | Out-Null
    Get-ChildItem -LiteralPath $webRootSource -Force |
        ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $artifactWebRoot -Recurse -Force }

    # Managed uploads belong to the target environment and must never be
    # promoted from a developer workstation. Versioned catalog/media assets
    # under uploads/bots and uploads/messages remain part of the artifact.
    foreach ($environmentOwnedPath in @('uploads\avatars', 'uploads\academies')) {
        $artifactEnvironmentOwnedPath = Join-Path $artifactWebRoot $environmentOwnedPath
        if (Test-Path -LiteralPath $artifactEnvironmentOwnedPath) {
            Remove-Item -LiteralPath $artifactEnvironmentOwnedPath -Recurse -Force
        }
    }

    $webConfigPath = Join-Path $artifact 'web.config'
    [xml]$webConfig = Get-Content -LiteralPath $webConfigPath -Raw
    $aspNetCore = $webConfig.SelectSingleNode('//aspNetCore')
    if ($null -eq $aspNetCore) { throw 'Published web.config does not contain aspNetCore configuration.' }
    $environmentVariables = $webConfig.CreateElement('environmentVariables')
    $runtimeSettings = @(
        @{ Name = 'ConnectionStrings__ChessDatabase'; Value = $connectionString },
        @{ Name = 'Jwt__SigningKey'; Value = $jwtSigningKey })
    if (-not [string]::IsNullOrWhiteSpace($googleClientId)) {
        $runtimeSettings += @(
            @{ Name = 'GoogleOAuth__ClientId'; Value = $googleClientId },
            @{ Name = 'GoogleOAuth__ClientSecret'; Value = $googleClientSecret })
    }
    foreach ($setting in $runtimeSettings) {
        $variable = $webConfig.CreateElement('environmentVariable')
        $variable.SetAttribute('name', $setting.Name)
        $variable.SetAttribute('value', $setting.Value)
        [void]$environmentVariables.AppendChild($variable)
    }
    [void]$aspNetCore.AppendChild($environmentVariables)
    $webConfig.Save($webConfigPath)

    & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Publish-LocalArtifact.ps1') -OutputPath $artifact -UseExistingPublishedOutput
    if ($LASTEXITCODE -ne 0) { throw 'Artifact manifest generation failed.' }
    & pwsh -NoProfile -File (Join-Path $PSScriptRoot 'Test-LocalArtifact.ps1') -ArtifactPath $artifact
    if ($LASTEXITCODE -ne 0) { throw 'Artifact validation failed.' }
}
finally {
    if (Test-Path -LiteralPath $scratch) { Remove-Item -LiteralPath $scratch -Recurse -Force }
}
