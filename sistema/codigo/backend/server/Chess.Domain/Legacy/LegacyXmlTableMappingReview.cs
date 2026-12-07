using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

public sealed class LegacyXmlTableMappingReview
{
    private LegacyXmlTableMappingReview() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StagingId { get; private set; }
    public Guid ReviewedByUserId { get; private set; }
    public string ContentSha256 { get; private set; } = string.Empty;
    public string TableId { get; private set; } = string.Empty;
    public bool IsApproved { get; private set; }
    public string Notes { get; private set; } = string.Empty;
    public string MappingJson { get; private set; } = "[]";
    public DateTimeOffset CreatedAtUtc { get; private set; }

    /// <summary>
    /// Database-assigned, monotonic evidence order. This is intentionally separate
    /// from wall-clock time so the selected mapping cannot depend on timestamp
    /// precision when two reviews are persisted in the same instant.
    /// </summary>
    public long ReviewOrder { get; private set; }

    public static LegacyXmlTableMappingReview Create(Guid stagingId, Guid reviewerUserId, string contentSha256, string tableId, bool isApproved, string? notes, string mappingJson, DateTimeOffset now)
    {
        var trimmedNotes = (notes ?? string.Empty).Trim();
        if (stagingId == Guid.Empty || reviewerUserId == Guid.Empty || contentSha256.Length != 64 || string.IsNullOrWhiteSpace(tableId) || mappingJson.Length == 0 || trimmedNotes.Length > 2000)
            throw new DomainException("legacy_xml.invalid_table_review", "The table review is incomplete or invalid.");
        return new LegacyXmlTableMappingReview
        {
            StagingId = stagingId,
            ReviewedByUserId = reviewerUserId,
            ContentSha256 = contentSha256,
            TableId = tableId.Trim(),
            IsApproved = isApproved,
            Notes = trimmedNotes,
            MappingJson = mappingJson,
            CreatedAtUtc = now
        };
    }
}
