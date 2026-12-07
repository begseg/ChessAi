using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

public enum LegacyWorkflowSuggestedDisposition
{
    PendingDecision,
    ReplaceWithTypedUseCase,
    Retire,
    Defer
}

/// <summary>
/// Immutable evidence of a workflow review. It stores no executable legacy payload
/// and deliberately records a suggestion, never a business approval.
/// </summary>
public sealed class LegacyWorkflowDispositionReview
{
    private LegacyWorkflowDispositionReview() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StagingId { get; private set; }
    public Guid ReviewedByUserId { get; private set; }
    public string ContentSha256 { get; private set; } = string.Empty;
    public string StagingKind { get; private set; } = "Workflow";
    public string WorkflowId { get; private set; } = string.Empty;
    public LegacyWorkflowSuggestedDisposition SuggestedDisposition { get; private set; }
    public string? SuggestedModernOperation { get; private set; }
    public string? SuggestedModernRoute { get; private set; }
    public bool RequiresManualReplacement { get; private set; }
    public int DeclaredActivityCount { get; private set; }
    public string DecisionOwner { get; private set; } = string.Empty;
    public string Notes { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }
    /// <summary>
    /// Database-assigned, globally monotonic order for review evidence. Timestamps remain
    /// descriptive; this value is the deterministic ordering boundary for "latest".
    /// </summary>
    public long ReviewOrder { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static LegacyWorkflowDispositionReview Create(
        Guid stagingId,
        Guid reviewerUserId,
        string contentSha256,
        LegacyWorkflowContract contract,
        string? decisionOwner,
        string? notes,
        DateTimeOffset now)
    {
        var owner = (decisionOwner ?? string.Empty).Trim();
        var reviewNotes = (notes ?? string.Empty).Trim();
        if (stagingId == Guid.Empty || reviewerUserId == Guid.Empty || contentSha256.Length != 64 || string.IsNullOrWhiteSpace(contract.WorkflowId) || owner.Length is < 2 or > 160 || reviewNotes.Length > 2000)
            throw new DomainException("legacy_workflow.invalid_review", "The workflow disposition review is incomplete or invalid.");

        return new LegacyWorkflowDispositionReview
        {
            StagingId = stagingId,
            ReviewedByUserId = reviewerUserId,
            ContentSha256 = contentSha256,
            StagingKind = "Workflow",
            WorkflowId = contract.WorkflowId.Trim(),
            SuggestedDisposition = Suggest(contract.ModernReplacement),
            SuggestedModernOperation = EmptyToNull(contract.ModernReplacement?.ModernOperation),
            SuggestedModernRoute = EmptyToNull(contract.ModernReplacement?.ModernRoute),
            RequiresManualReplacement = contract.RequiresManualReplacement,
            DeclaredActivityCount = contract.Activities.Count,
            DecisionOwner = owner,
            Notes = reviewNotes,
            CreatedAtUtc = now
        };
    }

    private static LegacyWorkflowSuggestedDisposition Suggest(LegacyWorkflowReplacement? replacement) => replacement?.Status switch
    {
        "Implemented" => LegacyWorkflowSuggestedDisposition.ReplaceWithTypedUseCase,
        "Deferred" => LegacyWorkflowSuggestedDisposition.Defer,
        _ => LegacyWorkflowSuggestedDisposition.PendingDecision
    };

    private static string? EmptyToNull(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
