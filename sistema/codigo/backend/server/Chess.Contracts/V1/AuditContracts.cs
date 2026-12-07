namespace Chess.Contracts.V1;

public sealed record AuditEventDto(Guid Id, Guid ActorUserId, string ActorDisplayName, string Method, string Route, int StatusCode, string Decision, string CorrelationId, DateTimeOffset OccurredAtUtc);
public sealed record AuditEventPageDto(IReadOnlyCollection<AuditEventDto> Items, int Page, int PageSize, int TotalCount, int TotalPages);
public sealed record ClassroomRecordingRetentionAuditDto(Guid Id, Guid ClassroomRecordingId, Guid ClassroomSessionId, int FragmentCount, long TotalBytes, DateTimeOffset ExpiredAtUtc, DateTimeOffset RemovedAtUtc);
