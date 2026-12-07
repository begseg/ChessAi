using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Chess.Contracts.V1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record InspectLegacyXmlRequest([param: Required, StringLength(1_000_000, MinimumLength = 1)] string Xml);
public sealed record LegacyXmlInspectionDto(string Kind, string? Identifier, int ElementCount, int CDataCount, string Sha256, bool IsQuarantined, IReadOnlyCollection<string> QuarantineReasons);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record StageLegacyXmlRequest([param: Required, StringLength(300, MinimumLength = 1)] string OriginLabel, [param: Required, StringLength(1_000_000, MinimumLength = 1)] string Xml);
public sealed record LegacyXmlStagingDto(Guid Id, string OriginLabel, string Kind, string? Identifier, string ContentSha256, bool IsQuarantined, IReadOnlyCollection<string> QuarantineReasons, DateTimeOffset CreatedAtUtc, long StagingOrder);
public sealed record LegacyXmlStagingSummaryDto(int Total, int Quarantined, int TableCount, int WorkflowCount, int OtherCount, int TablesWithoutApprovedReview, int WorkflowsWithoutDispositionReview);
public sealed record LegacyWorkflowReviewQueueDto(Guid StagingId, string WorkflowId, string Name, string OriginLabel, long StagingOrder, bool IsQuarantined, int DeclaredActivityCount, int ReviewedActivityCount, bool HasWorkflowReview, string State, LegacyWorkflowDispositionReviewDto? LatestDispositionReview);
public sealed record LegacyXmlTableColumnDto(string SourceId, string Name, string DataType, bool Required, string? ReferencedTableId, string Implementation, string? ProposedTargetField, bool RequiresManualReview);
public sealed record LegacyXmlTableFieldReviewRequest(string SourceId, string Disposition, string? TargetField);
public sealed record SubmitLegacyXmlTableContractReviewRequest(bool Approve, string? Notes, IReadOnlyCollection<LegacyXmlTableFieldReviewRequest> Fields);
public sealed record LegacyXmlTableMappingReviewDto(Guid Id, Guid StagingId, string TableId, bool IsApproved, string Notes, IReadOnlyCollection<LegacyXmlTableFieldReviewRequest> Fields, DateTimeOffset CreatedAtUtc, long ReviewOrder);
public sealed record LegacyXmlTableContractDto(Guid StagingId, string TableId, string SingularName, string PluralName, string? PhysicalName, string? ProposedTarget, bool AutomaticImportAllowed, IReadOnlyCollection<LegacyXmlTableColumnDto> Columns, LegacyXmlTableMappingReviewDto? LatestReview);
public sealed record LegacyWorkflowActivityDispositionReviewDto(Guid Id, Guid StagingId, string WorkflowId, string ActivityId, string ActivityName, string ActivityType, bool RequiresManualReplacement, string SuggestedDisposition, string DecisionOwner, string Notes, DateTimeOffset CreatedAtUtc, long ReviewOrder);
public sealed record LegacyWorkflowActivityDto(string Id, string Name, string Type, string? Mode, string? StoredProcedureName, IReadOnlyCollection<string> InputNames, bool RequiresManualReplacement, LegacyWorkflowActivityDispositionReviewDto? LatestDispositionReview);
public sealed record LegacyWorkflowReplacementDto(string ModernOperation, string? ModernRoute, string Status, string Note);
public sealed record SubmitLegacyWorkflowDispositionReviewRequest(string DecisionOwner, string? Notes);
public sealed record SubmitLegacyWorkflowActivityDispositionReviewRequest(string DecisionOwner, string? Notes);
public sealed record LegacyWorkflowDispositionReviewDto(Guid Id, Guid StagingId, string WorkflowId, string SuggestedDisposition, string? SuggestedModernOperation, string? SuggestedModernRoute, bool RequiresManualReplacement, int DeclaredActivityCount, string DecisionOwner, string Notes, DateTimeOffset CreatedAtUtc, long ReviewOrder);
public sealed record LegacyWorkflowContractDto(Guid StagingId, string WorkflowId, string Name, IReadOnlyCollection<string> AllowedInvokers, IReadOnlyCollection<string> OutputNames, IReadOnlyCollection<LegacyWorkflowActivityDto> Activities, bool RequiresManualReplacement, LegacyWorkflowReplacementDto? ModernReplacement, LegacyWorkflowDispositionReviewDto? LatestDispositionReview);
public sealed record LegacyCountryImportRowRequest(string? Code, string? Name, string? FlagImagePath);
public sealed record ImportLegacyCountriesRequest(Guid MappingReviewId, string SourceLabel, IReadOnlyCollection<LegacyCountryImportRowRequest> Rows);
public sealed record LegacyCountryImportRowDto(string SourceKey, string Disposition, Guid? TargetCountryId, string Reason, long RowOrder);
public sealed record LegacyCountryImportBatchDto(Guid Id, Guid MappingReviewId, string SourceLabel, string ContentSha256, int TotalRows, int ImportedRows, int SkippedRows, int QuarantinedRows, DateTimeOffset CreatedAtUtc, long BatchOrder, DateTimeOffset? CompletedAtUtc, Guid? RevertedByUserId, DateTimeOffset? RevertedAtUtc, Guid? RestoredByUserId, DateTimeOffset? RestoredAtUtc, string LifecycleState, bool IsReverted, IReadOnlyCollection<LegacyCountryImportRowDto> Rows, string MappingReviewContentSha256, string MappingReviewTableId);
public sealed record LegacyAcademyImportRowRequest(string? Code, string? Name, string? Description, Guid OwnerUserId, Guid? CountryId, string? WebsiteUrl, string? MobilePhone, string? LogoPath, string? BannerPath);
public sealed record ImportLegacyAcademiesRequest(Guid MappingReviewId, string SourceLabel, IReadOnlyCollection<LegacyAcademyImportRowRequest> Rows);
public sealed record LegacyAcademyImportRowDto(string SourceKey, string Disposition, Guid? TargetAcademyId, string Reason, long RowOrder);
public sealed record LegacyAcademyImportBatchDto(Guid Id, Guid MappingReviewId, string SourceLabel, string ContentSha256, int TotalRows, int ImportedRows, int SkippedRows, int QuarantinedRows, DateTimeOffset CreatedAtUtc, long BatchOrder, DateTimeOffset? CompletedAtUtc, Guid? RevertedByUserId, DateTimeOffset? RevertedAtUtc, Guid? RestoredByUserId, DateTimeOffset? RestoredAtUtc, string LifecycleState, bool IsReverted, IReadOnlyCollection<LegacyAcademyImportRowDto> Rows, string MappingReviewContentSha256, string MappingReviewTableId);
public sealed record LegacyCourseImportRowRequest(string? Code, string? Name, string? Description, Guid AcademyId, string? ImagePath, string? BannerPath);
public sealed record ImportLegacyCoursesRequest(Guid MappingReviewId, string SourceLabel, IReadOnlyCollection<LegacyCourseImportRowRequest> Rows);
public sealed record LegacyCourseImportRowDto(string SourceKey, string Disposition, Guid? TargetCourseId, string Reason, long RowOrder);
public sealed record LegacyCourseImportBatchDto(Guid Id, Guid MappingReviewId, string SourceLabel, string ContentSha256, int TotalRows, int ImportedRows, int SkippedRows, int QuarantinedRows, DateTimeOffset CreatedAtUtc, long BatchOrder, DateTimeOffset? CompletedAtUtc, Guid? RevertedByUserId, DateTimeOffset? RevertedAtUtc, Guid? RestoredByUserId, DateTimeOffset? RestoredAtUtc, string LifecycleState, bool IsReverted, IReadOnlyCollection<LegacyCourseImportRowDto> Rows, string MappingReviewContentSha256, string MappingReviewTableId);
public sealed record LegacyImportPreviewRowDto(string SourceKey, string Disposition, string Reason);
public sealed record LegacyImportPreviewDto(string Resource, string SourceLabel, string ContentSha256, int TotalRows, int ImportedRows, int SkippedRows, int QuarantinedRows, IReadOnlyCollection<LegacyImportPreviewRowDto> Rows);
public sealed record LegacyImportActivationPreviewDto(string Resource, Guid BatchId, string RequestedAction, bool IsNoOp, bool CanApply, int ImportedDestinationCount, IReadOnlyCollection<string> BlockingReasons);
