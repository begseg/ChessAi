[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$OutputPath,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$Version,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{7,40}$')][string]$Commit,
    [ValidateSet('Release')][string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')
$webRoot = Join-Path $repositoryRoot 'sistema\codigo\aplicaciones\apps\chess-web'
$apiProject = Join-Path $repositoryRoot 'sistema\codigo\backend\server\Chess.Api\Chess.Api.csproj'
$migrationRoot = Join-Path $repositoryRoot 'sistema\codigo\backend\server\Chess.Infrastructure\Persistence\Migrations'
$output = [IO.Path]::GetFullPath($OutputPath)

if (Test-Path -LiteralPath $output) {
    if (@(Get-ChildItem -LiteralPath $output -Force).Count -gt 0) { throw "Output directory must be empty: $output" }
}
else {
    New-Item -ItemType Directory -Path $output -Force | Out-Null
}

$previousCommit = $env:VITE_BUILD_COMMIT
try {
    $env:VITE_BUILD_COMMIT = $Commit
    & npm run build --prefix $webRoot
    if ($LASTEXITCODE -ne 0) { throw 'Frontend release build failed.' }
}
finally {
    $env:VITE_BUILD_COMMIT = $previousCommit
}

& dotnet publish $apiProject -c $Configuration --no-restore -o $output -p:UseAppHost=false -p:ContinuousIntegrationBuild=true -p:SourceRevisionId=$Commit
if ($LASTEXITCODE -ne 0) { throw 'API release publish failed.' }

$publishedWebRoot = Join-Path $output 'wwwroot'
if (Test-Path -LiteralPath $publishedWebRoot) { Remove-Item -LiteralPath $publishedWebRoot -Recurse -Force }
Copy-Item -LiteralPath (Join-Path $webRoot 'dist') -Destination $publishedWebRoot -Recurse

$settingsPath = Join-Path $output 'appsettings.json'
$settings = Get-Content -Raw -LiteralPath $settingsPath | ConvertFrom-Json
$settings.Build = [pscustomobject][ordered]@{
    Version = $Version
    Commit = $Commit.ToLowerInvariant()
    BuiltAtUtc = [DateTimeOffset]::UtcNow.ToString('O')
}
$settings | ConvertTo-Json -Depth 20 | Set-Content -LiteralPath $settingsPath -Encoding utf8NoBOM

$migrations = @(Get-ChildItem -LiteralPath $migrationRoot -Filter '*.cs' -File |
    Where-Object { $_.Name -ne 'ChessDbContextModelSnapshot.cs' -and $_.Name -notlike '*.Designer.cs' } |
    Sort-Object Name |
    ForEach-Object { $_.BaseName })

$files = @(Get-ChildItem -LiteralPath $output -Recurse -File |
    Where-Object Name -ne 'release-manifest.json' |
    Sort-Object FullName |
    ForEach-Object {
        [pscustomobject][ordered]@{
            Path = $_.FullName.Substring($output.Length).TrimStart('\', '/') -replace '\\', '/'
            Bytes = $_.Length
            Sha256 = (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash
        }
    })

[pscustomobject][ordered]@{
    SchemaVersion = 1
    Version = $Version
    Commit = $Commit.ToLowerInvariant()
    BuiltAtUtc = $settings.Build.BuiltAtUtc
    Configuration = $Configuration
    LatestModelMigration = $migrations[-1]
    Migrations = $migrations
    Files = $files
    Security = [pscustomobject][ordered]@{
        SecretsIncluded = $false
        LegacyAccess = 'not-accessed'
    }
} | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $output 'release-manifest.json') -Encoding utf8NoBOM

Write-Output "Release artifact created at $output"
