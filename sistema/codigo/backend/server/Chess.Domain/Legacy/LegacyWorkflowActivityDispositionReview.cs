using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

/// <summary>
/// Immutable technical review for one declared workflow activity. This is review evidence only;
/// it never stores, evaluates, or approves an executable legacy payload.
/// </summary>
public sealed class LegacyWorkflowActivityDispositionReview
{
    private LegacyWorkflowActivityDispositionReview() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StagingId { get; private set; }
    public Guid ReviewedByUserId { get; private set; }
    public string ContentSha256 { get; private set; } = string.Empty;
    public string StagingKind { get; private set; } = "Workflow";
    public string WorkflowId { get; private set; } = string.Empty;
    public string ActivityId { get; private set; } = string.Empty;
    public string ActivityName { get; private set; } = string.Empty;
    public string ActivityType { get; private set; } = string.Empty;
    public bool RequiresManualReplacement { get; private set; }
    public LegacyWorkflowSuggestedDisposition SuggestedDisposition { get; private set; }
    public string DecisionOwner { get; private set; } = string.Empty;
    public string Notes { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    /// <summary>
    /// Database-assigned, globally monotonic order for review evidence. Timestamps remain
    /// descriptive; this value is the deterministic ordering boundary for "latest".
    /// </summary>
    public long ReviewOrder { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static LegacyWorkflowActivityDispositionReview Create(
        Guid stagingId,
        Guid reviewerUserId,
        string contentSha256,
        LegacyWorkflowContract contract,
        LegacyWorkflowActivity activity,
        string? decisionOwner,
        string? notes,
        DateTimeOffset now)
    {
        var owner = (decisionOwner ?? string.Empty).Trim();
        var reviewNotes = (notes ?? string.Empty).Trim();
        if (stagingId == Guid.Empty || reviewerUserId == Guid.Empty || contentSha256.Length != 64 ||
            string.IsNullOrWhiteSpace(contract.WorkflowId) || string.IsNullOrWhiteSpace(activity.Id) ||
            owner.Length is < 2 or > 160 || reviewNotes.Length > 2000)
            throw new DomainException("legacy_workflow.invalid_activity_review", "The workflow activity disposition review is incomplete or invalid.");

        return new LegacyWorkflowActivityDispositionReview
        {
            StagingId = stagingId,
            ReviewedByUserId = reviewerUserId,
            ContentSha256 = contentSha256,
            StagingKind = "Workflow",
            WorkflowId = contract.WorkflowId.Trim(),
            ActivityId = activity.Id.Trim(),
            ActivityName = activity.Name.Trim(),
            ActivityType = activity.Type.Trim(),
            RequiresManualReplacement = activity.RequiresManualReplacement,
            SuggestedDisposition = LegacyWorkflowSuggestedDisposition.PendingDecision,
            DecisionOwner = owner,
            Notes = reviewNotes,
            CreatedAtUtc = now
        };
    }
}
