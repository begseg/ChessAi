using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Legacy;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Chess.Infrastructure.Persistence;

internal sealed class LegacyXmlStagingService(ChessDbContext db, IClock clock) : ILegacyXmlStagingService
{
    public async Task<LegacyXmlStagingDto> StageAsync(StageLegacyXmlRequest request, Guid actor, CancellationToken ct)
    {
        var inspection = LegacyXmlInspection.Inspect(request.Xml);
        var existing = await db.LegacyXmlStagingRecords.SingleOrDefaultAsync(item => item.ContentSha256 == inspection.Sha256 && item.OriginLabel == request.OriginLabel.Trim(), ct);
        if (existing is not null) return Map(existing);
        var record = LegacyXmlStagingRecord.Create(actor, request.OriginLabel, inspection, LegacyXmlInspection.RedactSecrets(request.Xml), clock.UtcNow);
        db.LegacyXmlStagingRecords.Add(record);
        await db.SaveChangesAsync(ct);
        return Map(record);
    }
    public async Task<IReadOnlyCollection<LegacyXmlStagingDto>> ListAsync(CancellationToken ct) => (await db.LegacyXmlStagingRecords.AsNoTracking().OrderByDescending(item => item.StagingOrder).Take(100).ToListAsync(ct)).Select(Map).ToArray();
    public async Task<LegacyXmlStagingSummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        var staged = db.LegacyXmlStagingRecords.AsNoTracking();
        var total = await staged.CountAsync(ct);
        var quarantined = await staged.CountAsync(item => item.IsQuarantined, ct);
        var tableCount = await staged.CountAsync(item => item.Kind == "Table", ct);
        var workflowCount = await staged.CountAsync(item => item.Kind == "Workflow", ct);
        var reviewedTables = db.LegacyXmlTableMappingReviews.AsNoTracking().Where(item => item.IsApproved).Select(item => item.StagingId);
        var reviewedWorkflows = db.LegacyWorkflowDispositionReviews.AsNoTracking().Select(item => item.StagingId);
        var pendingTables = await staged.CountAsync(item => item.Kind == "Table" && !reviewedTables.Contains(item.Id), ct);
        var pendingWorkflows = await staged.CountAsync(item => item.Kind == "Workflow" && !reviewedWorkflows.Contains(item.Id), ct);
        return new LegacyXmlStagingSummaryDto(total, quarantined, tableCount, workflowCount, total - tableCount - workflowCount, pendingTables, pendingWorkflows);
    }
    public async Task<IReadOnlyCollection<LegacyWorkflowReviewQueueDto>> ListWorkflowReviewQueueAsync(CancellationToken ct)
    {
        var workflows = await db.LegacyXmlStagingRecords.AsNoTracking()
            .Where(item => item.Kind == "Workflow")
            .OrderByDescending(item => item.StagingOrder)
            .Take(100)
            .ToListAsync(ct);
        if (workflows.Count == 0) return [];

        var stagingIds = workflows.Select(item => item.Id).ToArray();
        var contractReviews = await db.LegacyWorkflowDispositionReviews.AsNoTracking()
            .Where(item => stagingIds.Contains(item.StagingId))
            .OrderByDescending(item => item.ReviewOrder)
            .ToListAsync(ct);
        var activityReviews = await db.LegacyWorkflowActivityDispositionReviews.AsNoTracking()
            .Where(item => stagingIds.Contains(item.StagingId))
            .OrderByDescending(item => item.ReviewOrder)
            .ToListAsync(ct);
        var latestContracts = contractReviews.GroupBy(item => item.StagingId).ToDictionary(group => group.Key, group => group.First());
        var reviewedActivities = activityReviews
            .GroupBy(item => (item.StagingId, item.ActivityId))
            .ToDictionary(group => group.Key, group => group.First());

        return workflows.Select(staged =>
        {
            staged.EnsureSanitizedContentIntegrity();
            LegacyWorkflowContract contract;
            try
            {
                contract = LegacyWorkflowContractParser.Parse(staged.SanitizedXml);
            }
            catch (Chess.Domain.Common.DomainException)
            {
                // An old local staging record can predate the current workflow contract shape.
                // Keep it visible as blocked instead of making one invalid record hide the queue.
                return new LegacyWorkflowReviewQueueDto(staged.Id, staged.WorkflowContractId, string.Empty, staged.OriginLabel, staged.StagingOrder,
                    staged.IsQuarantined, 0, 0, false, "InvalidStagedContract", null);
            }
            var reviewedActivityCount = contract.Activities.Count(activity => reviewedActivities.ContainsKey((staged.Id, activity.Id)));
            var hasWorkflowReview = latestContracts.TryGetValue(staged.Id, out var latestReview);
            var state = !hasWorkflowReview
                ? "AwaitingWorkflowReview"
                : reviewedActivityCount < contract.Activities.Count
                    ? "AwaitingActivityReviews"
                    : "ReadyForExternalDecision";
            return new LegacyWorkflowReviewQueueDto(staged.Id, contract.WorkflowId, contract.Name, staged.OriginLabel, staged.StagingOrder,
                staged.IsQuarantined, contract.Activities.Count, reviewedActivityCount, hasWorkflowReview, state,
                latestReview is null ? null : MapWorkflowReview(latestReview));
        }).ToArray();
    }
    public async Task<LegacyXmlTableContractDto> GetTableContractAsync(Guid stagingId, CancellationToken ct)
    {
        var staged = await db.LegacyXmlStagingRecords.AsNoTracking().SingleOrDefaultAsync(item => item.Id == stagingId, ct)
            ?? throw new Chess.Domain.Common.DomainException("legacy_xml.staging_not_found", "XML staging record was not found.");
        staged.EnsureSanitizedContentIntegrity();
        var contract = LegacyXmlTableContractParser.Parse(staged.SanitizedXml);
        var review = await db.LegacyXmlTableMappingReviews.AsNoTracking().Where(item => item.StagingId == stagingId).OrderByDescending(item => item.ReviewOrder).FirstOrDefaultAsync(ct);
        return MapContract(staged.Id, contract, review);
    }
    public async Task<LegacyWorkflowContractDto> GetWorkflowContractAsync(Guid stagingId, CancellationToken ct)
    {
        var staged = await db.LegacyXmlStagingRecords.AsNoTracking().SingleOrDefaultAsync(item => item.Id == stagingId, ct)
            ?? throw new Chess.Domain.Common.DomainException("legacy_xml.staging_not_found", "XML staging record was not found.");
        staged.EnsureSanitizedContentIntegrity();
        var contract = LegacyWorkflowContractParser.Parse(staged.SanitizedXml);
        var review = await db.LegacyWorkflowDispositionReviews.AsNoTracking().Where(item => item.StagingId == stagingId).OrderByDescending(item => item.ReviewOrder).FirstOrDefaultAsync(ct);
        var activityReviews = await db.LegacyWorkflowActivityDispositionReviews.AsNoTracking()
            .Where(item => item.StagingId == stagingId)
            .OrderByDescending(item => item.ReviewOrder)
            .ToListAsync(ct);
        var latestActivityReviews = activityReviews
            .GroupBy(item => item.ActivityId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => MapWorkflowActivityReview(group.First()), StringComparer.Ordinal);
        return new LegacyWorkflowContractDto(staged.Id, contract.WorkflowId, contract.Name, contract.AllowedInvokers, contract.OutputNames,
            contract.Activities.Select(activity => new LegacyWorkflowActivityDto(activity.Id, activity.Name, activity.Type, activity.Mode, activity.StoredProcedureName, activity.InputNames, activity.RequiresManualReplacement,
                latestActivityReviews.GetValueOrDefault(activity.Id))).ToArray(),
            contract.RequiresManualReplacement,
            contract.ModernReplacement is null ? null : new LegacyWorkflowReplacementDto(contract.ModernReplacement.ModernOperation, contract.ModernReplacement.ModernRoute, contract.ModernReplacement.Status, contract.ModernReplacement.Note),
            review is null ? null : MapWorkflowReview(review));
    }

    public async Task<LegacyWorkflowDispositionReviewDto> ReviewWorkflowContractAsync(Guid stagingId, SubmitLegacyWorkflowDispositionReviewRequest request, Guid actor, CancellationToken ct)
    {
        var staged = await db.LegacyXmlStagingRecords.SingleOrDefaultAsync(item => item.Id == stagingId, ct)
            ?? throw new Chess.Domain.Common.DomainException("legacy_xml.staging_not_found", "XML staging record was not found.");
        staged.EnsureSanitizedContentIntegrity();
        var contract = LegacyWorkflowContractParser.Parse(staged.SanitizedXml);
        var review = LegacyWorkflowDispositionReview.Create(stagingId, actor, staged.ContentSha256, contract, request.DecisionOwner, request.Notes, clock.UtcNow);
        db.LegacyWorkflowDispositionReviews.Add(review);
        await db.SaveChangesAsync(ct);
        return MapWorkflowReview(review);
    }

    public async Task<LegacyWorkflowActivityDispositionReviewDto> ReviewWorkflowActivityAsync(Guid stagingId, string activityId, SubmitLegacyWorkflowActivityDispositionReviewRequest request, Guid actor, CancellationToken ct)
    {
        var staged = await db.LegacyXmlStagingRecords.SingleOrDefaultAsync(item => item.Id == stagingId, ct)
            ?? throw new Chess.Domain.Common.DomainException("legacy_xml.staging_not_found", "XML staging record was not found.");
        staged.EnsureSanitizedContentIntegrity();
        var contract = LegacyWorkflowContractParser.Parse(staged.SanitizedXml);
        var normalizedActivityId = (activityId ?? string.Empty).Trim();
        var activity = contract.Activities.SingleOrDefault(item => string.Equals(item.Id, normalizedActivityId, StringComparison.Ordinal));
        if (activity is null)
            throw new Chess.Domain.Common.DomainException("legacy_workflow.activity_not_found", "The declared workflow activity was not found in the staged contract.");
        var review = LegacyWorkflowActivityDispositionReview.Create(stagingId, actor, staged.ContentSha256, contract, activity, request.DecisionOwner, request.Notes, clock.UtcNow);
        db.LegacyWorkflowActivityDispositionReviews.Add(review);
        await db.SaveChangesAsync(ct);
        return MapWorkflowActivityReview(review);
    }
    public async Task<LegacyXmlTableMappingReviewDto> ReviewTableContractAsync(Guid stagingId, SubmitLegacyXmlTableContractReviewRequest request, Guid actor, CancellationToken ct)
    {
        var staged = await db.LegacyXmlStagingRecords.SingleOrDefaultAsync(item => item.Id == stagingId, ct)
            ?? throw new Chess.Domain.Common.DomainException("legacy_xml.staging_not_found", "XML staging record was not found.");
        staged.EnsureSanitizedContentIntegrity();
        var contract = LegacyXmlTableContractParser.Parse(staged.SanitizedXml);
        var fields = ValidateFields(contract, request.Fields);
        var review = LegacyXmlTableMappingReview.Create(stagingId, actor, staged.ContentSha256, contract.TableId, request.Approve, request.Notes, JsonSerializer.Serialize(fields), clock.UtcNow);
        db.LegacyXmlTableMappingReviews.Add(review);
        await db.SaveChangesAsync(ct);
        return MapReview(review);
    }

    private static LegacyXmlTableContractDto MapContract(Guid stagingId, LegacyXmlTableContract contract, LegacyXmlTableMappingReview? review) => new(
        stagingId, contract.TableId, contract.SingularName, contract.PluralName, contract.PhysicalName, contract.ProposedTarget, contract.AutomaticImportAllowed,
        contract.Columns.Select(column => new LegacyXmlTableColumnDto(column.SourceId, column.Name, column.DataType, column.Required, column.ReferencedTableId, column.Implementation, column.ProposedTargetField, column.RequiresManualReview)).ToArray(),
        review is null ? null : MapReview(review));

    private static List<LegacyXmlTableFieldReviewRequest> ValidateFields(LegacyXmlTableContract contract, IReadOnlyCollection<LegacyXmlTableFieldReviewRequest>? requested)
    {
        if (requested is null || requested.Count != contract.Columns.Count || contract.Columns.Any(column => string.IsNullOrWhiteSpace(column.SourceId)))
            throw new Chess.Domain.Common.DomainException("legacy_xml.invalid_table_review", "Every table column must have one review decision.");
        var bySource = requested.GroupBy(field => (field.SourceId ?? string.Empty).Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.OrdinalIgnoreCase);
        if (bySource.Any(pair => pair.Key.Length == 0 || pair.Value.Length != 1) || contract.Columns.Any(column => !bySource.ContainsKey(column.SourceId)))
            throw new Chess.Domain.Common.DomainException("legacy_xml.invalid_table_review", "Review fields must match the staged table columns exactly once.");
        var reviewed = new List<LegacyXmlTableFieldReviewRequest>(contract.Columns.Count);
        foreach (var column in contract.Columns)
        {
            var field = bySource[column.SourceId][0];
            var disposition = (field.Disposition ?? string.Empty).Trim();
            if (disposition is not ("Mapped" or "Ignored" or "ManualReview"))
                throw new Chess.Domain.Common.DomainException("legacy_xml.invalid_table_review", "A field disposition must be Mapped, Ignored or ManualReview.");
            var target = string.IsNullOrWhiteSpace(field.TargetField) ? null : field.TargetField.Trim();
            if (target?.Length > 200 || (disposition == "Mapped" && target is null) || (disposition != "Mapped" && target is not null) || (column.RequiresManualReview && disposition == "Mapped"))
                throw new Chess.Domain.Common.DomainException("legacy_xml.invalid_table_review", "The selected disposition is not valid for one of the table fields.");
            reviewed.Add(new LegacyXmlTableFieldReviewRequest(column.SourceId, disposition, target));
        }
        return reviewed;
    }

    private static LegacyXmlTableMappingReviewDto MapReview(LegacyXmlTableMappingReview item) => new(item.Id, item.StagingId, item.TableId, item.IsApproved, item.Notes, JsonSerializer.Deserialize<LegacyXmlTableFieldReviewRequest[]>(item.MappingJson) ?? [], item.CreatedAtUtc, item.ReviewOrder);
    private static LegacyWorkflowDispositionReviewDto MapWorkflowReview(LegacyWorkflowDispositionReview item) => new(item.Id, item.StagingId, item.WorkflowId, item.SuggestedDisposition.ToString(), item.SuggestedModernOperation, item.SuggestedModernRoute, item.RequiresManualReplacement, item.DeclaredActivityCount, item.DecisionOwner, item.Notes, item.CreatedAtUtc, item.ReviewOrder);
    private static LegacyWorkflowActivityDispositionReviewDto MapWorkflowActivityReview(LegacyWorkflowActivityDispositionReview item) => new(item.Id, item.StagingId, item.WorkflowId, item.ActivityId, item.ActivityName, item.ActivityType, item.RequiresManualReplacement, item.SuggestedDisposition.ToString(), item.DecisionOwner, item.Notes, item.CreatedAtUtc, item.ReviewOrder);
    private static LegacyXmlStagingDto Map(LegacyXmlStagingRecord item) => new(item.Id, item.OriginLabel, item.Kind, item.Identifier, item.ContentSha256, item.IsQuarantined, string.IsNullOrWhiteSpace(item.QuarantineReasons) ? [] : item.QuarantineReasons.Split('\n', StringSplitOptions.RemoveEmptyEntries), item.CreatedAtUtc, item.StagingOrder);
}
