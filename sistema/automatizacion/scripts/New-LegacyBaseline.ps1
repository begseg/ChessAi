[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Container })]
    [string]$LegacyRoot,

    [Parameter(Mandatory)]
    [string]$OutputPath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# This script deliberately reads the legacy tree only. It records aggregate SHA-256
# fingerprints, never file contents, connection strings, tokens, or personal data.
$includedRoots = @(
    'App_GlobalResources', 'App_Start', 'App_Themes', 'Config', 'Core', 'DataForms',
    'Environments', 'Handlers', 'InnerModels', 'Scripts', 'Styles', 'UserControls',
    'Widgets', 'WS', 'XML', 'XMLModelProvider'
)
$topLevelPatterns = @('*.aspx', '*.config', '*.json', '*.xml', '*.xaml', '*.cs', '*.js', '*.css')
$excludedPathSegments = @('\.git\', '\bin\', '\obj\', '\.vs\', '\Backups\', '\Logs\', '\Files\')

function Get-Fingerprint([System.IO.FileInfo[]]$Files, [string]$BasePath) {
    $entries = foreach ($file in $Files) {
        $relativePath = [System.IO.Path]::GetRelativePath($BasePath, $file.FullName).Replace('\', '/')
        $fileHash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "{0}|{1}|{2}" -f $relativePath, $file.Length, $fileHash
    }

    $orderedEntries = @($entries | Sort-Object)
    $payload = [System.Text.Encoding]::UTF8.GetBytes(($orderedEntries -join "`n"))
    $aggregateHash = [System.Security.Cryptography.SHA256]::HashData($payload)

    [PSCustomObject]@{
        fileCount = $orderedEntries.Count
        totalBytes = [long](($Files | Measure-Object -Property Length -Sum).Sum)
        sha256 = ([System.BitConverter]::ToString($aggregateHash)).Replace('-', '').ToLowerInvariant()
    }
}

function Get-EligibleFiles([string]$Path, [bool]$Recurse) {
    $files = if ($Recurse) {
        Get-ChildItem -LiteralPath $Path -File -Recurse -Force
    }
    else {
        Get-ChildItem -LiteralPath $Path -File -Force
    }

    @($files | Where-Object {
        $candidate = $_.FullName
        -not ($excludedPathSegments | Where-Object { $candidate.IndexOf($_, [System.StringComparison]::OrdinalIgnoreCase) -ge 0 })
    })
}

$legacyRootFull = (Resolve-Path -LiteralPath $LegacyRoot).Path
$rootSnapshots = [ordered]@{}

foreach ($root in $includedRoots) {
    $path = Join-Path $legacyRootFull $root
    if (Test-Path -LiteralPath $path -PathType Container) {
        $rootSnapshots[$root] = Get-Fingerprint (Get-EligibleFiles $path $true) $path
    }
}

$topLevelFiles = foreach ($pattern in $topLevelPatterns) {
    Get-ChildItem -LiteralPath $legacyRootFull -File -Filter $pattern -Force
}
$rootSnapshots['_root'] = Get-Fingerprint @($topLevelFiles | Sort-Object FullName -Unique) $legacyRootFull

$manifest = [ordered]@{
    schemaVersion = 1
    generatedAtUtc = [DateTime]::UtcNow.ToString('O')
    legacyRoot = $legacyRootFull
    accessMode = 'read-only'
    purpose = 'Immutable migration baseline; aggregate file fingerprints only.'
    includedRoots = $includedRoots
    excludedPathSegments = $excludedPathSegments
    snapshots = $rootSnapshots
}

$outputDirectory = Split-Path -Parent $OutputPath
if ($outputDirectory) {
    [System.IO.Directory]::CreateDirectory($outputDirectory) | Out-Null
}

$manifest | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $OutputPath -Encoding utf8NoBOM
Write-Output "Baseline written to $OutputPath"
