[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..\..')
$report = Join-Path ([IO.Path]::GetTempPath()) ("chessai-dotnet-vulnerabilities-{0}.json" -f [Guid]::NewGuid().ToString('N'))
try {
    & dotnet list (Join-Path $root 'ChessModern.sln') package --vulnerable --include-transitive --format json | Set-Content -LiteralPath $report -Encoding utf8NoBOM
    if ($LASTEXITCODE -ne 0) { throw 'dotnet package vulnerability audit failed.' }

    $json = Get-Content -Raw -LiteralPath $report | ConvertFrom-Json
    $vulnerable = @(
        foreach ($project in @($json.projects)) {
            $frameworksProperty = $project.PSObject.Properties['frameworks']
            if ($null -eq $frameworksProperty) { continue }
            foreach ($framework in @($frameworksProperty.Value)) {
                foreach ($propertyName in @('topLevelPackages', 'transitivePackages')) {
                    $packagesProperty = $framework.PSObject.Properties[$propertyName]
                    if ($null -eq $packagesProperty) { continue }
                    foreach ($package in @($packagesProperty.Value)) {
                        if ($null -ne $package.PSObject.Properties['vulnerabilities']) { $package }
                    }
                }
            }
        }
    )
    if ($vulnerable.Count -gt 0) {
        $names = $vulnerable | ForEach-Object { $_.id } | Sort-Object -Unique
        throw "Vulnerable NuGet dependencies detected: $($names -join ', ')"
    }

    Write-Output 'No vulnerable NuGet dependencies detected.'
}
finally {
    Remove-Item -LiteralPath $report -Force -ErrorAction SilentlyContinue
}
