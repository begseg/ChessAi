[CmdletBinding()]
param(
    [string]$DbaEvidencePath = (Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) 'evidence/fase8/DBA_RESTORE_EVIDENCE_TEMPLATE.json'),
    [switch]$AllowPending
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $DbaEvidencePath -PathType Leaf)) { throw 'DBA restore evidence was not found. No backup or restore was attempted.' }

$evidence = Get-Content -Raw -LiteralPath $DbaEvidencePath | ConvertFrom-Json
$approved = $evidence.status -eq 'Approved' -and
    $evidence.environment -eq 'isolated-copy' -and
    $evidence.backupRestored -eq $true -and
    $evidence.rollbackVerified -eq $true -and
    $evidence.rpoMinutes -is [ValueType] -and $evidence.rpoMinutes -gt 0 -and
    $evidence.rtoMinutes -is [ValueType] -and $evidence.rtoMinutes -gt 0 -and
    $null -ne $evidence.executedAt

$result = [pscustomobject]@{
    Status = if ($approved) { 'ReadyForApprovedRecoveryDrill' } else { 'PendingDbaEvidence' }
    EvidencePath = (Resolve-Path -LiteralPath $DbaEvidencePath).Path
    BackupOrRestoreExecuted = $false
    RollbackExecuted = $false
}
$result | Format-List

if (-not $approved -and -not $AllowPending) { throw 'Recovery preflight is pending DBA approval and verified isolated-copy restore evidence. No state was changed.' }
if (-not $approved) { Write-Output 'Recovery preflight intentionally remains pending; template validated without executing backup, restore, or rollback.' }
else { Write-Output 'Recovery preflight evidence is complete. This script still did not execute backup, restore, or rollback.' }
