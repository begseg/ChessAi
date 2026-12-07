using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

public sealed class LegacyXmlStagingRecord
{
    private LegacyXmlStagingRecord() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UploadedByUserId { get; private set; }
    public string OriginLabel { get; private set; } = string.Empty;
    public string Kind { get; private set; } = string.Empty;
    public string? Identifier { get; private set; }
    /// <summary>
    /// Non-null anchor used only by Table mapping reviews. It is the inspected
    /// table identifier for a Table contract and empty for every other staged
    /// XML kind, so a review cannot relabel a staged contract through SQL.
    /// </summary>
    public string TableContractId { get; private set; } = string.Empty;
    /// <summary>
    /// Non-null anchor used only by Workflow review evidence. It is the
    /// inspected workflow identifier for a Workflow contract and empty for
    /// every other staged XML kind, so a review cannot be relabelled through
    /// a direct database write.
    /// </summary>
    public string WorkflowContractId { get; private set; } = string.Empty;
    public string ContentSha256 { get; private set; } = string.Empty;
    public string SanitizedXml { get; private set; } = string.Empty;
    /// <summary>Fingerprint of the redacted XML used by all contract parsers.</summary>
    public string SanitizedContentSha256 { get; private set; } = string.Empty;
    public string QuarantineReasons { get; private set; } = string.Empty;
    public bool IsQuarantined { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    /// <summary>
    /// Database-assigned, monotonic evidence order. Staging is the first durable
    /// boundary for a legacy contract, so its review queue must not depend on
    /// wall-clock precision when two records share a timestamp.
    /// </summary>
    public long StagingOrder { get; private set; }
    public static LegacyXmlStagingRecord Create(Guid userId, string? originLabel, LegacyXmlInspectionResult inspection, string sanitizedXml, DateTimeOffset now)
    {
        var origin = (originLabel ?? string.Empty).Trim();
        if (userId == Guid.Empty || origin.Length is < 1 or > 300 || origin.Any(char.IsControl) || sanitizedXml.Length == 0) throw new DomainException("legacy_xml.invalid_staging", "Origin and XML staging content are required.");
        var tableContractId = string.Equals(inspection.Kind, "Table", StringComparison.Ordinal)
            ? (inspection.Identifier ?? string.Empty).Trim()
            : string.Empty;
        var workflowContractId = string.Equals(inspection.Kind, "Workflow", StringComparison.Ordinal)
            ? (inspection.Identifier ?? string.Empty).Trim()
            : string.Empty;
        return new LegacyXmlStagingRecord { UploadedByUserId = userId, OriginLabel = origin, Kind = inspection.Kind, Identifier = inspection.Identifier, TableContractId = tableContractId, WorkflowContractId = workflowContractId, ContentSha256 = inspection.Sha256, SanitizedXml = sanitizedXml, SanitizedContentSha256 = LegacyXmlInspection.SanitizedContentSha256(sanitizedXml), QuarantineReasons = string.Join("\n", inspection.QuarantineReasons), IsQuarantined = inspection.IsQuarantined, CreatedAtUtc = now };
    }

    /// <summary>
    /// Fails closed if local staged evidence was changed after it was accepted.
    /// The original-source fingerprint remains separate because secret redaction
    /// intentionally changes the persisted XML text.
    /// </summary>
    public void EnsureSanitizedContentIntegrity()
    {
        var expected = LegacyXmlInspection.SanitizedContentSha256(SanitizedXml);
        if (!string.Equals(SanitizedContentSha256, expected, StringComparison.Ordinal))
            throw new DomainException("legacy_xml.staged_content_integrity_failed", "The staged XML integrity check failed; restage it from an approved read-only source.");
    }
}
