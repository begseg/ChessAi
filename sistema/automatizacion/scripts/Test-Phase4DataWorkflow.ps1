[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$required = @(
    'server/Chess.Domain/Legacy/LegacyWorkflowDispositionReview.cs',
    'server/Chess.Domain/Legacy/LegacyWorkflowActivityDispositionReview.cs',
    'server/Chess.Api/Infrastructure/ChessDbContextDesignTimeFactory.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105111429_AddLegacyWorkflowDispositionReviews.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105121839_AddLegacyWorkflowActivityDispositionReviews.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105124250_AddDeterministicWorkflowReviewOrdering.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105131058_AddDeterministicTableMappingReviewOrdering.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105133041_AddDeterministicLegacyImportBatchOrdering.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105135214_AddDeterministicLegacyXmlStagingOrdering.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105143439_AddDeterministicLegacyImportRowOrdering.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105152211_AddLegacyXmlAuditActorIntegrity.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105155238_AddLegacyImportRestoreAuditActors.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105161306_AddLegacyImportBatchLifecycleState.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105170043_AddLegacyXmlReviewFingerprintIntegrity.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105170409_AddLegacyImportBatchReviewFingerprintForeignKeys.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105173147_AddLegacyImportBatchContractTypeIntegrity.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105181237_AddLegacyImportBatchReconciliationConstraints.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105184500_AddLegacyImportBatchLifecycleAuditConstraints.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105192525_AddLegacyImportBatchChronologyConstraints.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105193846_AddLegacyImportBatchCompletionChronologyConstraints.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105195455_AddLegacyXmlSanitizedContentIntegrity.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105200234_AddLegacyImportQuarantineTargetConstraints.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105204558_AddLegacyImportImportedTargetConstraints.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105215123_AddLegacyImportBatchApprovalIntegrity.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105220141_AddLegacyImportBatchApprovalConstraints.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105232641_RecoverLegacyXmlContractIntegrity.cs',
    'server/Chess.Infrastructure/Persistence/Migrations/20261105235535_AddLegacyWorkflowReviewContractIdentity.cs',
    'docs/architecture/FASE_04_MODELO_DATOS_Y_WORKFLOWS.md'
)

foreach ($relativePath in $required) {
    if (-not (Test-Path (Join-Path $root $relativePath))) { throw "Missing Phase 04 artifact: $relativePath" }
}

$migration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105111429_AddLegacyWorkflowDispositionReviews.cs')
if ($migration -notmatch 'CreateTable\(' -or $migration -notmatch 'LegacyWorkflowDispositionReviews') { throw 'The Phase 04 migration must create the workflow disposition table.' }
if ($migration -match 'AddColumn\(' -or $migration -match 'AlterColumn\(' -or $migration -match 'DropColumn\(') { throw 'The Phase 04 migration must remain isolated from unrelated schema changes.' }
if ($migration -notmatch 'DropTable\(') { throw 'The Phase 04 migration must include its reversible Down operation.' }

$activityMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105121839_AddLegacyWorkflowActivityDispositionReviews.cs')
if ($activityMigration -notmatch 'CreateTable\(' -or $activityMigration -notmatch 'LegacyWorkflowActivityDispositionReviews') { throw 'The Phase 04 activity migration must create the per-activity disposition table.' }
if ($activityMigration -match 'AddColumn\(' -or $activityMigration -match 'AlterColumn\(' -or $activityMigration -match 'DropColumn\(') { throw 'The Phase 04 activity migration must remain isolated from unrelated schema changes.' }
if ($activityMigration -notmatch 'DropTable\(') { throw 'The Phase 04 activity migration must include its reversible Down operation.' }

$orderingMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105124250_AddDeterministicWorkflowReviewOrdering.cs')
if ($orderingMigration -notmatch 'CreateSequence\(' -or $orderingMigration -notmatch 'LegacyWorkflowReviewOrder') { throw 'The Phase 04 ordering migration must create the isolated review-order sequence.' }
if ($orderingMigration -notmatch 'ReviewOrder' -or $orderingMigration -notmatch 'NEXT VALUE FOR \[migration\]\.\[LegacyWorkflowReviewOrder\]') { throw 'Workflow reviews must use the database-assigned ordering value.' }
if ($orderingMigration -notmatch 'DropSequence\(' -or $orderingMigration -notmatch 'DropColumn\(') { throw 'The Phase 04 ordering migration must reverse its sequence and ordering columns.' }

$tableOrderingMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105131058_AddDeterministicTableMappingReviewOrdering.cs')
if ($tableOrderingMigration -notmatch 'LegacyXmlTableMappingReviews' -or $tableOrderingMigration -notmatch 'ReviewOrder' -or $tableOrderingMigration -notmatch 'NEXT VALUE FOR \[migration\]\.\[LegacyWorkflowReviewOrder\]') { throw 'Table mapping reviews must receive the database-assigned ordering value.' }
if ($tableOrderingMigration -notmatch 'DropColumn\(' -or $tableOrderingMigration -notmatch 'CreatedAtUtc') { throw 'The table review ordering migration must restore its previous index and remove its ordering column on rollback.' }

$batchOrderingMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105133041_AddDeterministicLegacyImportBatchOrdering.cs')
if ($batchOrderingMigration -notmatch 'LegacyImportBatchOrder' -or $batchOrderingMigration -notmatch 'LegacyCountryImportBatches' -or $batchOrderingMigration -notmatch 'LegacyAcademyImportBatches' -or $batchOrderingMigration -notmatch 'LegacyCourseImportBatches') { throw 'The import-batch ordering migration must cover every reviewed XML import aggregate.' }
if ($batchOrderingMigration -notmatch 'BatchOrder' -or $batchOrderingMigration -notmatch 'NEXT VALUE FOR \[migration\]\.\[LegacyImportBatchOrder\]') { throw 'Import batches must use a database-assigned order instead of a timestamp tie-breaker.' }
if ($batchOrderingMigration -notmatch 'DropSequence\(' -or ([regex]::Matches($batchOrderingMigration, 'DropColumn\(').Count -lt 3)) { throw 'The import-batch ordering migration must reverse its columns and sequence.' }

$stagingOrderingMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105135214_AddDeterministicLegacyXmlStagingOrdering.cs')
if ($stagingOrderingMigration -notmatch 'LegacyXmlStagingOrder' -or $stagingOrderingMigration -notmatch 'LegacyXmlStaging' -or $stagingOrderingMigration -notmatch 'StagingOrder') { throw 'The XML staging ordering migration must cover the staging evidence queue.' }
if ($stagingOrderingMigration -notmatch 'NEXT VALUE FOR \[migration\]\.\[LegacyXmlStagingOrder\]' -or $stagingOrderingMigration -notmatch 'DropSequence\(' -or $stagingOrderingMigration -notmatch 'DropColumn\(') { throw 'Staging ordering must be database-assigned and reversible.' }

$rowOrderingMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105143439_AddDeterministicLegacyImportRowOrdering.cs')
if ($rowOrderingMigration -notmatch 'LegacyImportRowOrder' -or $rowOrderingMigration -notmatch 'LegacyCountryImportRows' -or $rowOrderingMigration -notmatch 'LegacyAcademyImportRows' -or $rowOrderingMigration -notmatch 'LegacyCourseImportRows') { throw 'The import-row ordering migration must cover every reviewed XML import aggregate.' }
if ($rowOrderingMigration -notmatch 'RowOrder' -or $rowOrderingMigration -notmatch 'NEXT VALUE FOR \[migration\]\.\[LegacyImportRowOrder\]') { throw 'Import rows must use a database-assigned order instead of a timestamp tie-breaker.' }
if ($rowOrderingMigration -notmatch 'DropSequence\(' -or ([regex]::Matches($rowOrderingMigration, 'DropColumn\(').Count -lt 3)) { throw 'The import-row ordering migration must reverse its columns and sequence.' }

$actorIntegrityMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105152211_AddLegacyXmlAuditActorIntegrity.cs')
if ($actorIntegrityMigration -notmatch 'FK_LegacyXmlStaging_Users_UploadedByUserId' -or $actorIntegrityMigration -notmatch 'FK_LegacyXmlTableMappingReviews_Users_ReviewedByUserId') { throw 'XML staging and table-review evidence must reference durable actor accounts.' }
if ($actorIntegrityMigration -notmatch 'ReferentialAction.Restrict' -or ([regex]::Matches($actorIntegrityMigration, 'CreateIndex\(').Count -lt 2) -or ([regex]::Matches($actorIntegrityMigration, 'DropForeignKey\(').Count -lt 2)) { throw 'XML evidence actor integrity must be indexed and reversible.' }

$restoreActorMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105155238_AddLegacyImportRestoreAuditActors.cs')
if ($restoreActorMigration -notmatch 'LegacyCountryImportBatches' -or $restoreActorMigration -notmatch 'LegacyAcademyImportBatches' -or $restoreActorMigration -notmatch 'LegacyCourseImportBatches' -or $restoreActorMigration -notmatch 'RestoredByUserId' -or $restoreActorMigration -notmatch 'RestoredAtUtc') { throw 'Every local XML import batch must preserve restoration actor and timestamp.' }
if ($restoreActorMigration -notmatch 'ReferentialAction.Restrict' -or ([regex]::Matches($restoreActorMigration, 'CreateIndex\(').Count -lt 6) -or ([regex]::Matches($restoreActorMigration, 'DropForeignKey\(').Count -lt 3) -or ([regex]::Matches($restoreActorMigration, 'DropColumn\(').Count -lt 6)) { throw 'Restore audit actors must be indexed, restrictive and reversible.' }

$lifecycleMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105161306_AddLegacyImportBatchLifecycleState.cs')
if ($lifecycleMigration -notmatch 'LegacyCountryImportBatches' -or $lifecycleMigration -notmatch 'LegacyAcademyImportBatches' -or $lifecycleMigration -notmatch 'LegacyCourseImportBatches' -or $lifecycleMigration -notmatch 'LifecycleState') { throw 'Every local XML import batch must retain an explicit lifecycle state.' }
if ($lifecycleMigration -notmatch "N'Reverted'" -or ([regex]::Matches($lifecycleMigration, 'CreateIndex\(').Count -lt 3) -or ([regex]::Matches($lifecycleMigration, 'DropColumn\(').Count -lt 3)) { throw 'Lifecycle state must preserve unambiguous historical reversions, be queryable and be reversible.' }

$fingerprintIntegrityMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105170043_AddLegacyXmlReviewFingerprintIntegrity.cs')
if ($fingerprintIntegrityMigration -notmatch 'AK_LegacyXmlStaging_Id_ContentSha256' -or $fingerprintIntegrityMigration -notmatch 'LegacyXmlTableMappingReviews' -or $fingerprintIntegrityMigration -notmatch 'LegacyWorkflowDispositionReviews' -or $fingerprintIntegrityMigration -notmatch 'LegacyWorkflowActivityDispositionReviews') { throw 'Every XML review must be bound to the exact staged-content fingerprint.' }
if (([regex]::Matches($fingerprintIntegrityMigration, 'StagingId", "ContentSha256').Count -lt 3) -or ([regex]::Matches($fingerprintIntegrityMigration, 'DropForeignKey\(').Count -lt 6) -or $fingerprintIntegrityMigration -notmatch 'DropUniqueConstraint\(') { throw 'XML review fingerprint integrity must have composite restrictive FKs and a reversible rollback.' }

$batchFingerprintMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105170409_AddLegacyImportBatchReviewFingerprintForeignKeys.cs')
if ($batchFingerprintMigration -notmatch 'LegacyCountryImportBatches' -or $batchFingerprintMigration -notmatch 'LegacyAcademyImportBatches' -or $batchFingerprintMigration -notmatch 'LegacyCourseImportBatches' -or $batchFingerprintMigration -notmatch 'MappingReviewContentSha256') { throw 'Every local XML import batch must retain the fingerprint of its reviewed contract.' }
if ($batchFingerprintMigration -notmatch 'AK_LegacyXmlTableMappingReviews_Id_ContentSha256' -or ([regex]::Matches($batchFingerprintMigration, 'MappingReviewId", "MappingReviewContentSha256').Count -lt 3) -or ([regex]::Matches($batchFingerprintMigration, 'DropForeignKey\(').Count -lt 6)) { throw 'Import batches must bind to the exact reviewed XML contract through reversible composite foreign keys.' }
if ($batchFingerprintMigration -notmatch 'UPDATE batch' -or ([regex]::Matches($batchFingerprintMigration, 'DropIndex\(').Count -lt 3) -or $batchFingerprintMigration -notmatch 'DropUniqueConstraint\(') { throw 'The fingerprint migration must backfill only local review data and reverse its indexes and alternate key.' }

$batchContractTypeMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105173147_AddLegacyImportBatchContractTypeIntegrity.cs')
if ($batchContractTypeMigration -notmatch 'MappingReviewTableId' -or $batchContractTypeMigration -notmatch 'AK_LegacyXmlTableMappingReviews_Id_ContentSha256_TableId' -or $batchContractTypeMigration -notmatch 'LegacyCountryImportBatches' -or $batchContractTypeMigration -notmatch 'LegacyAcademyImportBatches' -or $batchContractTypeMigration -notmatch 'LegacyCourseImportBatches') { throw 'Every local XML import batch must preserve the reviewed Table contract type.' }
if (([regex]::Matches($batchContractTypeMigration, 'MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId').Count -lt 6) -or ([regex]::Matches($batchContractTypeMigration, 'DropForeignKey\(').Count -lt 6) -or $batchContractTypeMigration -notmatch 'DropUniqueConstraint\(' -or ([regex]::Matches($batchContractTypeMigration, 'DropColumn\(').Count -lt 3)) { throw 'The reviewed Table type migration must use reversible composite foreign keys for every local batch.' }

$reconciliationMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105181237_AddLegacyImportBatchReconciliationConstraints.cs')
if ($reconciliationMigration -notmatch 'CK_LegacyCountryImportBatches_ReconciledCounts' -or $reconciliationMigration -notmatch 'CK_LegacyAcademyImportBatches_ReconciledCounts' -or $reconciliationMigration -notmatch 'CK_LegacyCourseImportBatches_ReconciledCounts') { throw 'Every local XML import batch must enforce durable reconciled counts.' }
if (([regex]::Matches($reconciliationMigration, 'AddCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($reconciliationMigration, 'DropCheckConstraint\(').Count -ne 3) -or $reconciliationMigration -notmatch 'CompletedAtUtc') { throw 'The reconciliation migration must be reversible and require a completed, reconciled batch.' }

$lifecycleAuditMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105184500_AddLegacyImportBatchLifecycleAuditConstraints.cs')
if ($lifecycleAuditMigration -notmatch 'CK_LegacyCountryImportBatches_LifecycleAudit' -or $lifecycleAuditMigration -notmatch 'CK_LegacyAcademyImportBatches_LifecycleAudit' -or $lifecycleAuditMigration -notmatch 'CK_LegacyCourseImportBatches_LifecycleAudit') { throw 'Every local XML import batch must enforce a coherent lifecycle audit trail.' }
if (([regex]::Matches($lifecycleAuditMigration, 'AddCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($lifecycleAuditMigration, 'DropCheckConstraint\(').Count -ne 3) -or $lifecycleAuditMigration -notmatch 'RestoredAtUtc' -or $lifecycleAuditMigration -notmatch "LifecycleState] = 'Reverted'") { throw 'The lifecycle-audit migration must be reversible and require coherent rollback and restoration evidence.' }

$chronologyMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105192525_AddLegacyImportBatchChronologyConstraints.cs')
if ($chronologyMigration -notmatch 'CK_LegacyCountryImportBatches_LifecycleAudit' -or $chronologyMigration -notmatch 'CK_LegacyAcademyImportBatches_LifecycleAudit' -or $chronologyMigration -notmatch 'CK_LegacyCourseImportBatches_LifecycleAudit') { throw 'Every local XML import batch must receive the chronology constraint upgrade.' }
if (([regex]::Matches($chronologyMigration, 'DropCheckConstraint\(').Count -ne 6) -or ([regex]::Matches($chronologyMigration, 'AddCheckConstraint\(').Count -ne 6) -or ([regex]::Matches($chronologyMigration, 'RevertedAtUtc\] >= \[CompletedAtUtc\]').Count -lt 3)) { throw 'The chronology migration must enforce rollback chronology for every lifecycle state that retains rollback evidence, and restore the previous version on rollback.' }

$completionChronologyMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105193846_AddLegacyImportBatchCompletionChronologyConstraints.cs')
if ($completionChronologyMigration -notmatch 'CK_LegacyCountryImportBatches_ReconciledCounts' -or $completionChronologyMigration -notmatch 'CK_LegacyAcademyImportBatches_ReconciledCounts' -or $completionChronologyMigration -notmatch 'CK_LegacyCourseImportBatches_ReconciledCounts') { throw 'Every local XML import batch must receive the completion chronology upgrade.' }
if (([regex]::Matches($completionChronologyMigration, 'DropCheckConstraint\(').Count -ne 6) -or ([regex]::Matches($completionChronologyMigration, 'AddCheckConstraint\(').Count -ne 6) -or ([regex]::Matches($completionChronologyMigration, 'CompletedAtUtc\] >= \[CreatedAtUtc\]').Count -lt 3)) { throw 'The completion chronology migration must enforce completion at or after local batch creation and restore the previous constraints on rollback.' }

$sanitizedContentMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105195455_AddLegacyXmlSanitizedContentIntegrity.cs')
if ($sanitizedContentMigration -notmatch 'SanitizedContentSha256' -or $sanitizedContentMigration -notmatch 'HASHBYTES' -or $sanitizedContentMigration -notmatch 'LegacyXmlStaging') { throw 'The staged XML integrity migration must persist and backfill the redacted-contract fingerprint.' }
if ($sanitizedContentMigration -notmatch 'CK_LegacyXmlStaging_SanitizedContentSha256' -or $sanitizedContentMigration -notmatch 'DropCheckConstraint\(' -or $sanitizedContentMigration -notmatch 'DropColumn\(') { throw 'The staged XML integrity migration must constrain the fingerprint and remain reversible.' }

$quarantineTargetMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105200234_AddLegacyImportQuarantineTargetConstraints.cs')
if ($quarantineTargetMigration -notmatch 'CK_LegacyCountryImportRows_QuarantineTarget' -or $quarantineTargetMigration -notmatch 'CK_LegacyAcademyImportRows_QuarantineTarget' -or $quarantineTargetMigration -notmatch 'CK_LegacyCourseImportRows_QuarantineTarget') { throw 'Every local XML import row family must prevent quarantined evidence from claiming a destination.' }
if (([regex]::Matches($quarantineTargetMigration, 'AddCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($quarantineTargetMigration, 'DropCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($quarantineTargetMigration, "Disposition\] <> 'Quarantined'").Count -ne 3)) { throw 'The quarantine-target migration must protect every row family and remain reversible.' }

$importedTargetMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105204558_AddLegacyImportImportedTargetConstraints.cs')
if ($importedTargetMigration -notmatch 'CK_LegacyCountryImportRows_ImportedTarget' -or $importedTargetMigration -notmatch 'CK_LegacyAcademyImportRows_ImportedTarget' -or $importedTargetMigration -notmatch 'CK_LegacyCourseImportRows_ImportedTarget') { throw 'Every local XML import row family must require a destination for imported evidence.' }
if (([regex]::Matches($importedTargetMigration, 'AddCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($importedTargetMigration, 'DropCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($importedTargetMigration, "Disposition\] <> 'Imported'").Count -ne 3)) { throw 'The imported-target migration must protect every row family and remain reversible.' }

$recoveryMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105232641_RecoverLegacyXmlContractIntegrity.cs')
$rowDispositionMigration = $recoveryMigration
if ($rowDispositionMigration -notmatch 'CK_LegacyCountryImportRows_Disposition' -or $rowDispositionMigration -notmatch 'CK_LegacyAcademyImportRows_Disposition' -or $rowDispositionMigration -notmatch 'CK_LegacyCourseImportRows_Disposition') { throw 'Every local XML import row family must restrict disposition to the declared enum values.' }
if (([regex]::Matches($rowDispositionMigration, 'CK_Legacy(?:Country|Academy|Course)ImportRows_Disposition').Count -lt 6) -or ([regex]::Matches($rowDispositionMigration, "Disposition\] IN \('Imported', 'Skipped', 'Quarantined'\)").Count -ne 3)) { throw 'The import-row disposition recovery must constrain every family and remain reversible.' }

$approvalIntegrityMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105215123_AddLegacyImportBatchApprovalIntegrity.cs')
if ($approvalIntegrityMigration -notmatch 'MappingReviewIsApproved' -or $approvalIntegrityMigration -notmatch 'AK_LegacyXmlTableMappingReviews_Id_ContentSha256_TableId_IsApproved' -or $approvalIntegrityMigration -notmatch 'LegacyCountryImportBatches' -or $approvalIntegrityMigration -notmatch 'LegacyAcademyImportBatches' -or $approvalIntegrityMigration -notmatch 'LegacyCourseImportBatches') { throw 'Every local XML import batch must retain the approval state of its reviewed contract.' }
if (([regex]::Matches($approvalIntegrityMigration, 'MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved').Count -lt 6) -or ([regex]::Matches($approvalIntegrityMigration, 'DropForeignKey\(').Count -lt 6) -or $approvalIntegrityMigration -notmatch 'DropUniqueConstraint\(' -or ([regex]::Matches($approvalIntegrityMigration, 'DropColumn\(').Count -lt 3)) { throw 'Approved-contract integrity must use reversible composite foreign keys for every local batch.' }

$approvalConstraintMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105220141_AddLegacyImportBatchApprovalConstraints.cs')
if ($approvalConstraintMigration -notmatch 'CK_LegacyCountryImportBatches_MappingReviewApproved' -or $approvalConstraintMigration -notmatch 'CK_LegacyAcademyImportBatches_MappingReviewApproved' -or $approvalConstraintMigration -notmatch 'CK_LegacyCourseImportBatches_MappingReviewApproved') { throw 'Every local XML import batch must reject an unapproved reviewed-contract key.' }
if (([regex]::Matches($approvalConstraintMigration, 'AddCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($approvalConstraintMigration, 'DropCheckConstraint\(').Count -ne 3) -or ([regex]::Matches($approvalConstraintMigration, 'MappingReviewIsApproved\] = 1').Count -ne 3)) { throw 'Approved-contract checks must be reversible and require approval for every local batch.' }

$tableReviewAnchorMigration = $recoveryMigration
if ($tableReviewAnchorMigration -notmatch 'TableContractId' -or $tableReviewAnchorMigration -notmatch 'AK_LegacyXmlStaging_Id_ContentSha256_TableContractId' -or $tableReviewAnchorMigration -notmatch 'FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256_TableId') { throw 'A Table review must be bound to the inspected staged Table contract identity.' }
if ($tableReviewAnchorMigration -notmatch 'CK_LegacyXmlStaging_TableContractAnchor' -or $tableReviewAnchorMigration -notmatch 'CK_LegacyXmlTableMappingReviews_TableId' -or $tableReviewAnchorMigration -notmatch 'UPDATE \[migration\]\.\[LegacyXmlStaging\]') { throw 'The staged Table-contract anchor must be constrained, backfilled only locally and reversible.' }
if (([regex]::Matches($tableReviewAnchorMigration, 'DropForeignKey\(').Count -lt 2) -or ([regex]::Matches($tableReviewAnchorMigration, 'DropCheckConstraint\(').Count -lt 2) -or $tableReviewAnchorMigration -notmatch 'DropUniqueConstraint\(' -or $tableReviewAnchorMigration -notmatch 'DropColumn\(') { throw 'The staged Table-contract anchor migration must restore its preceding FK, checks, key and column on rollback.' }

$workflowKindMigration = $recoveryMigration
if ($workflowKindMigration -notmatch 'AK_LegacyXmlStaging_Id_ContentSha256_Kind' -or $workflowKindMigration -notmatch 'LegacyWorkflowDispositionReviews' -or $workflowKindMigration -notmatch 'LegacyWorkflowActivityDispositionReviews') { throw 'Workflow reviews must be bound to a staged Workflow contract identity.' }
if (([regex]::Matches($workflowKindMigration, 'StagingId", "ContentSha256", "StagingKind').Count -lt 2) -or ([regex]::Matches($workflowKindMigration, 'CK_LegacyWorkflow.*_StagingKind').Count -lt 4) -or ([regex]::Matches($workflowKindMigration, 'DropForeignKey\(').Count -lt 2) -or $workflowKindMigration -notmatch 'DropUniqueConstraint\(' -or ([regex]::Matches($workflowKindMigration, 'DropColumn\(').Count -lt 2)) { throw 'Workflow-kind integrity must use reversible composite FKs and checks for both review families.' }

$workflowContractIdentityMigration = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/Migrations/20261105235535_AddLegacyWorkflowReviewContractIdentity.cs')
if ($workflowContractIdentityMigration -notmatch 'WorkflowContractId' -or $workflowContractIdentityMigration -notmatch 'AK_LegacyXmlStaging_Id_ContentSha256_WorkflowContractId' -or $workflowContractIdentityMigration -notmatch 'CK_LegacyXmlStaging_ContractAnchors') { throw 'Workflow-review evidence must retain an exact staged Workflow contract anchor.' }
if (([regex]::Matches($workflowContractIdentityMigration, 'StagingId", "ContentSha256", "WorkflowId').Count -lt 4) -or ([regex]::Matches($workflowContractIdentityMigration, 'FK_LegacyWorkflow.*_WorkflowId').Count -lt 4) -or $workflowContractIdentityMigration -notmatch 'DropColumn\(' -or $workflowContractIdentityMigration -notmatch 'CK_LegacyXmlStaging_TableContractAnchor') { throw 'Workflow-review identity must replace the kind-only FKs with reversible exact contract FKs for both review families.' }

$service = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/LegacyXmlStagingService.cs')
if ($service -notmatch 'ReviewWorkflowContractAsync' -or $service -notmatch 'LegacyWorkflowDispositionReview' -or $service -notmatch 'ReviewWorkflowActivityAsync' -or $service -notmatch 'LegacyWorkflowActivityDispositionReview' -or $service -notmatch 'LegacyXmlTableMappingReview' -or ([regex]::Matches($service, 'OrderByDescending\(item => item\.ReviewOrder\)').Count -lt 2) -or $service -notmatch 'OrderByDescending\(item => item\.StagingOrder\)') { throw 'XML review and staging evidence must use persisted deterministic ordering.' }
if (([regex]::Matches($service, 'EnsureSanitizedContentIntegrity\(\)').Count -ne 5)) { throw 'Every staged contract read or review must verify its redacted XML fingerprint first.' }

$context = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/ChessDbContext.cs')
if ($context -notmatch 'UploadedByUserId\)\.OnDelete\(DeleteBehavior\.Restrict\)' -or $context -notmatch 'ReviewedByUserId\)\.OnDelete\(DeleteBehavior\.Restrict\)') { throw 'EF must protect the XML staging and table-review audit actors with restricted foreign keys.' }
if (([regex]::Matches($context, 'HasAlternateKey\(x => new \{ x\.Id, x\.ContentSha256 \}\)').Count -lt 2) -or $context -notmatch 'HasAlternateKey\(x => new \{ x\.Id, x\.ContentSha256, x\.WorkflowContractId \}\)' -or $context -notmatch 'HasAlternateKey\(x => new \{ x\.Id, x\.ContentSha256, x\.TableId, x\.IsApproved \}\)' -or ([regex]::Matches($context, 'HasForeignKey\(x => new \{ x\.StagingId, x\.ContentSha256, x\.WorkflowId \}\)').Count -ne 2) -or ([regex]::Matches($context, 'HasForeignKey\(x => new \{ x\.StagingId, x\.ContentSha256, x\.TableId \}\)').Count -ne 1) -or ([regex]::Matches($context, 'HasForeignKey\(x => new \{ x\.MappingReviewId, x\.MappingReviewContentSha256, x\.MappingReviewTableId, x\.MappingReviewIsApproved \}\)').Count -ne 3)) { throw 'EF must bind XML reviews to exact staged contract identities and every import batch to its exact approved reviewed contract type.' }
if (([regex]::Matches($context, 'CK_LegacyWorkflow(?:Activity)?DispositionReviews_StagingKind').Count -ne 2) -or ([regex]::Matches($context, 'StagingKind\)\.HasMaxLength\(40\)\.HasDefaultValue\("Workflow"\)').Count -ne 2)) { throw 'EF must constrain workflow reviews to staged Workflow records.' }
if (([regex]::Matches($context, 'ReconciledCounts').Count -ne 3) -or ([regex]::Matches($context, 'CompletedAtUtc\] IS NOT NULL').Count -ne 3) -or ([regex]::Matches($context, 'CompletedAtUtc\] >= \[CreatedAtUtc\]').Count -ne 3)) { throw 'EF must enforce reconciled batches whose completion is not before their local creation.' }
if (([regex]::Matches($context, 'CK_Legacy(?:Country|Academy|Course)ImportBatches_LifecycleAudit').Count -ne 3) -or ([regex]::Matches($context, 'RevertedAtUtc\] >= \[CompletedAtUtc\]').Count -lt 3) -or ([regex]::Matches($context, 'RestoredAtUtc\] >= \[RevertedAtUtc\]').Count -ne 3)) { throw 'EF must enforce chronological, reversible import-batch lifecycle audit evidence for every state retaining a lifecycle transition.' }
if ($context -notmatch 'CK_LegacyXmlStaging_SanitizedContentSha256' -or $context -notmatch 'SanitizedContentSha256') { throw 'EF must retain a constrained fingerprint for the redacted XML contract it parses.' }
if (([regex]::Matches($context, 'CK_Legacy(?:Country|Academy|Course)ImportRows_QuarantineTarget').Count -ne 3) -or ([regex]::Matches($context, "Disposition\] <> 'Quarantined'").Count -ne 3)) { throw 'EF must prevent quarantined XML import evidence from retaining a local target in every row family.' }
if (([regex]::Matches($context, 'CK_Legacy(?:Country|Academy|Course)ImportRows_ImportedTarget').Count -ne 3) -or ([regex]::Matches($context, "Disposition\] <> 'Imported'").Count -ne 3)) { throw 'EF must require a local target for imported XML evidence in every row family.' }
if (([regex]::Matches($context, 'CK_Legacy(?:Country|Academy|Course)ImportRows_Disposition').Count -ne 3) -or ([regex]::Matches($context, "Disposition\] IN \('Imported', 'Skipped', 'Quarantined'\)").Count -ne 3)) { throw 'EF must restrict every XML import row family to declared disposition values.' }
if (([regex]::Matches($context, 'CK_Legacy(?:Country|Academy|Course)ImportBatches_MappingReviewApproved').Count -ne 3) -or ([regex]::Matches($context, 'MappingReviewIsApproved\] = 1').Count -ne 3)) { throw 'EF must require that every local import batch carries an approved reviewed-contract key.' }
if ($context -notmatch 'CK_LegacyXmlStaging_ContractAnchors' -or $context -notmatch 'CK_LegacyXmlTableMappingReviews_TableId' -or $context -notmatch 'HasAlternateKey\(x => new \{ x\.Id, x\.ContentSha256, x\.TableContractId \}\)' -or $context -notmatch 'HasAlternateKey\(x => new \{ x\.Id, x\.ContentSha256, x\.WorkflowContractId \}\)' -or $context -notmatch 'HasForeignKey\(x => new \{ x\.StagingId, x\.ContentSha256, x\.TableId \}\)') { throw 'EF must bind Table and Workflow reviews to their exact inspected staged identifiers.' }

$imports = Get-Content -Raw (Join-Path $root 'server/Chess.Infrastructure/Persistence/LegacyDataImportService.cs')
if (([regex]::Matches($imports, 'OrderByDescending\(item => item\.BatchOrder\)').Count -ne 3) -or $imports -notmatch 'batch\.BatchOrder') { throw 'Country, academy and course import evidence must expose the persisted batch ordering.' }
if (([regex]::Matches($imports, 'OrderBy\(item => item\.RowOrder\)').Count -lt 7) -or ([regex]::Matches($imports, 'row\.RowOrder').Count -lt 3)) { throw 'Country, academy and course import evidence must use and expose persisted row ordering.' }
if (([regex]::Matches($imports, 'batch\.Restore\(actor, clock\.UtcNow\)').Count -ne 3) -or ([regex]::Matches($imports, 'batch\.RestoredByUserId').Count -lt 3) -or ([regex]::Matches($imports, 'batch\.LifecycleState\.ToString\(\)').Count -lt 3) -or ([regex]::Matches($imports, 'batch\.IsReverted').Count -lt 3)) { throw 'Restore operations must retain the durable actor and expose the explicit current lifecycle state.' }
if (([regex]::Matches($imports, 'review\.ContentSha256, actor, sourceLabel').Count -ne 3) -or ([regex]::Matches($imports, 'batch\.MappingReviewContentSha256').Count -lt 3) -or ([regex]::Matches($imports, 'batch\.MappingReviewTableId').Count -lt 3)) { throw 'Every new batch and its contract projection must preserve the reviewed XML fingerprint and Table type.' }

$controller = Get-Content -Raw (Join-Path $root 'server/Chess.Api/Controllers/LegacyXmlInspectionController.cs')
if ($controller -notmatch 'workflow-contract/reviews' -or $controller -notmatch 'workflow-contract/activities/\{activityId\}/reviews') { throw 'The protected workflow-review endpoint is missing.' }

Write-Output 'Phase 04 data/workflow structural checks passed. No legacy path was read or written by this script.'
