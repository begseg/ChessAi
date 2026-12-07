using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

public enum LegacyImportRowDisposition { Imported, Skipped, Quarantined }

/// <summary>
/// The durable operational state of a locally staged import batch. This is not
/// inferred from wall-clock timestamps because a revert and restore can share
/// the same timestamp precision.
/// </summary>
public enum LegacyImportBatchLifecycleState { Active, Reverted }

public sealed class LegacyCountryImportBatch
{
    private LegacyCountryImportBatch() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MappingReviewId { get; private set; }
    /// <summary>The immutable XML-contract fingerprint of the reviewed mapping that authorized this batch.</summary>
    public string MappingReviewContentSha256 { get; private set; } = string.Empty;
    /// <summary>
    /// The immutable Table contract kind required by this batch. It is part of the
    /// database FK so a country batch cannot be linked to a review for another Table.
    /// </summary>
    public string MappingReviewTableId { get; private set; } = "Pais";
    /// <summary>
    /// Snapshot of the approval state required by the reviewed contract. It is part
    /// of the durable foreign key so a batch cannot be attached to an unapproved
    /// mapping review by bypassing the import service.
    /// </summary>
    public bool MappingReviewIsApproved { get; private set; } = true;
    public Guid RequestedByUserId { get; private set; }
    public string SourceLabel { get; private set; } = string.Empty;
    public string ContentSha256 { get; private set; } = string.Empty;
    public int TotalRows { get; private set; }
    public int ImportedRows { get; private set; }
    public int SkippedRows { get; private set; }
    public int QuarantinedRows { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    /// <summary>
    /// Database-assigned order used to present import evidence deterministically when
    /// multiple batches have the same wall-clock timestamp.
    /// </summary>
    public long BatchOrder { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public Guid? RevertedByUserId { get; private set; }
    public DateTimeOffset? RevertedAtUtc { get; private set; }
    public Guid? RestoredByUserId { get; private set; }
    public DateTimeOffset? RestoredAtUtc { get; private set; }
    public LegacyImportBatchLifecycleState LifecycleState { get; private set; } = LegacyImportBatchLifecycleState.Active;
    public bool IsReverted => LifecycleState == LegacyImportBatchLifecycleState.Reverted;

    public static LegacyCountryImportBatch Create(Guid mappingReviewId, string mappingReviewContentSha256, Guid requestedByUserId, string? sourceLabel, string contentSha256, int totalRows, DateTimeOffset now)
    {
        var source = (sourceLabel ?? string.Empty).Trim();
        if (mappingReviewId == Guid.Empty || requestedByUserId == Guid.Empty || source.Length is < 1 or > 300 || mappingReviewContentSha256.Length != 64 || contentSha256.Length != 64 || totalRows is < 1 or > 10_000)
            throw new DomainException("legacy_import.invalid_batch", "The import batch is incomplete or invalid.");
        return new LegacyCountryImportBatch { MappingReviewId = mappingReviewId, MappingReviewContentSha256 = mappingReviewContentSha256, RequestedByUserId = requestedByUserId, SourceLabel = source, ContentSha256 = contentSha256, TotalRows = totalRows, CreatedAtUtc = now };
    }

    public void Complete(int importedRows, int skippedRows, int quarantinedRows, DateTimeOffset now)
    {
        if (importedRows < 0 || skippedRows < 0 || quarantinedRows < 0 || importedRows + skippedRows + quarantinedRows != TotalRows)
            throw new DomainException("legacy_import.invalid_counts", "The import reconciliation counts are invalid.");
        if (IsReverted || CompletedAtUtc is not null || now < CreatedAtUtc)
            throw new DomainException("legacy_import.invalid_completion_transition", "A batch can only be completed once before it is reverted, at or after its creation.");
        ImportedRows = importedRows;
        SkippedRows = skippedRows;
        QuarantinedRows = quarantinedRows;
        CompletedAtUtc = now;
    }

    public bool Revert(Guid actor, DateTimeOffset now)
    {
        if (actor == Guid.Empty) throw new DomainException("legacy_import.rollback_actor_required", "A rollback actor is required.");
        if (CompletedAtUtc is null || now < CompletedAtUtc.Value)
            throw new DomainException("legacy_import.rollback_requires_completed_batch", "A batch can only be reverted after its completed reconciliation.");
        if (IsReverted) return false;
        RevertedByUserId = actor;
        RevertedAtUtc = now;
        LifecycleState = LegacyImportBatchLifecycleState.Reverted;
        return true;
    }

    public bool Restore(Guid actor, DateTimeOffset now)
    {
        if (actor == Guid.Empty) throw new DomainException("legacy_import.restore_actor_required", "A restore actor is required.");
        if (RevertedAtUtc is not null && now < RevertedAtUtc.Value)
            throw new DomainException("legacy_import.restore_before_rollback", "A batch cannot be restored before its rollback timestamp.");
        if (!IsReverted) return false;
        RestoredByUserId = actor;
        RestoredAtUtc = now;
        LifecycleState = LegacyImportBatchLifecycleState.Active;
        return true;
    }
}

public sealed class LegacyCountryImportRow
{
    private LegacyCountryImportRow() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid BatchId { get; private set; }
    public string SourceKey { get; private set; } = string.Empty;
    public string SourceSha256 { get; private set; } = string.Empty;
    public LegacyImportRowDisposition Disposition { get; private set; }
    public Guid? TargetCountryId { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    /// <summary>
    /// Database-assigned, monotonic order for the reconciliation evidence inside
    /// one import batch. This deliberately does not depend on wall-clock precision.
    /// </summary>
    public long RowOrder { get; private set; }

    public static LegacyCountryImportRow Create(Guid batchId, string? sourceKey, string sourceSha256, LegacyImportRowDisposition disposition, Guid? targetCountryId, string? reason, DateTimeOffset now)
    {
        var key = (sourceKey ?? string.Empty).Trim();
        var detail = (reason ?? string.Empty).Trim();
        if (batchId == Guid.Empty || key.Length is < 1 or > 80 || sourceSha256.Length != 64 || detail.Length > 1000 || (disposition == LegacyImportRowDisposition.Imported && targetCountryId is null) || (disposition == LegacyImportRowDisposition.Quarantined && targetCountryId is not null))
            throw new DomainException("legacy_import.invalid_row", "The import row audit is invalid.");
        return new LegacyCountryImportRow { BatchId = batchId, SourceKey = key, SourceSha256 = sourceSha256, Disposition = disposition, TargetCountryId = targetCountryId, Reason = detail, CreatedAtUtc = now };
    }
}
