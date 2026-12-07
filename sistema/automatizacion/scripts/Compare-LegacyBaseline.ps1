[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })]
    [string]$ReferencePath,

    [Parameter(Mandatory)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })]
    [string]$CandidatePath
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

# This comparator never accesses legacy. It only compares two aggregate manifests
# produced by New-LegacyBaseline.ps1, which contain paths, counts and hashes only.
$reference = Get-Content -LiteralPath $ReferencePath -Raw | ConvertFrom-Json
$candidate = Get-Content -LiteralPath $CandidatePath -Raw | ConvertFrom-Json

if ($reference.schemaVersion -ne 1 -or $candidate.schemaVersion -ne 1) {
    throw 'Unsupported legacy baseline schema version.'
}

$rootNames = @(
    $reference.snapshots.PSObject.Properties.Name +
    $candidate.snapshots.PSObject.Properties.Name |
    Sort-Object -Unique
)
$changes = foreach ($rootName in $rootNames) {
    $before = $reference.snapshots.$rootName
    $after = $candidate.snapshots.$rootName
    if ($null -eq $before -or $null -eq $after -or
        $before.sha256 -ne $after.sha256 -or
        $before.fileCount -ne $after.fileCount -or
        $before.totalBytes -ne $after.totalBytes) {
        [PSCustomObject]@{
            root = $rootName
            referenceFileCount = if ($null -eq $before) { $null } else { $before.fileCount }
            candidateFileCount = if ($null -eq $after) { $null } else { $after.fileCount }
            referenceTotalBytes = if ($null -eq $before) { $null } else { $before.totalBytes }
            candidateTotalBytes = if ($null -eq $after) { $null } else { $after.totalBytes }
            referenceSha256 = if ($null -eq $before) { $null } else { $before.sha256 }
            candidateSha256 = if ($null -eq $after) { $null } else { $after.sha256 }
        }
    }
}

[PSCustomObject]@{
    referenceGeneratedAtUtc = $reference.generatedAtUtc
    candidateGeneratedAtUtc = $candidate.generatedAtUtc
    accessMode = 'read-only manifests'
    matches = @($changes).Count -eq 0
    changedRoots = @($changes)
} | ConvertTo-Json -Depth 4

if (@($changes).Count -gt 0) { exit 1 }
