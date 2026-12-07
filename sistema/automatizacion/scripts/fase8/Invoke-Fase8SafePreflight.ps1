[CmdletBinding()]
param(
    [ValidatePattern('^http://(localhost|127\.0\.0\.1|\[::1\])(:\d+)?$')]
    [string]$ApiBaseUrl = 'http://127.0.0.1:5080',
    [switch]$SkipBrowser
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)

Write-Output 'Fase 08 safe preflight begins. Scope: static files, loopback GET/navigation, and pending-only DBA preflight.'
& (Join-Path $PSScriptRoot 'Test-Fase8QualityArtifacts.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8NegativeCoverage.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8ExecutionManifest.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8ExecutionEnablementGuide.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8LoadAndRecoveryReadiness.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8EvidenceLedger.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8OperationalRunbooks.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8ClosureGateMatrix.ps1')
& (Join-Path $PSScriptRoot 'Test-Fase8ClosureAudit.ps1')
& (Join-Path $PSScriptRoot 'Invoke-Fase8ReadinessProbe.ps1') -ApiBaseUrl $ApiBaseUrl
& (Join-Path $PSScriptRoot 'Invoke-Fase8AnonymousAuthorizationProbe.ps1') -ApiBaseUrl $ApiBaseUrl
& (Join-Path $PSScriptRoot 'Invoke-Fase8PublicHeaderProbe.ps1') -ApiBaseUrl $ApiBaseUrl
& (Join-Path $PSScriptRoot 'Invoke-Fase8PublicErrorProbe.ps1') -ApiBaseUrl $ApiBaseUrl
& (Join-Path $PSScriptRoot 'Invoke-Fase8RecoveryPreflight.ps1') -AllowPending

if (-not $SkipBrowser) {
    & (Join-Path $PSScriptRoot 'Invoke-Fase8PublicE2E.ps1') -ApiBaseUrl $ApiBaseUrl
}

[pscustomobject]@{
    ApiBaseUrl = $ApiBaseUrl
    BrowserExecuted = -not $SkipBrowser
    DatabaseMutation = $false
    LegacyAccess = $false
    ExternalProviderAccess = $false
    AuthenticatedFixtureExecution = $false
    RecoveryExecution = $false
    Status = 'CompletedWithExplicitFindingsAndGates'
} | Format-List

Write-Output 'Fase 08 safe preflight completed. Findings/gates remain documented; no functional state was changed.'
