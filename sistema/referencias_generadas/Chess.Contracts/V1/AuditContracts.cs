namespace Chess.Contracts.V1;
public sealed record AuditEventDto(Guid Id, Guid ActorUserId, string ActorDisplayName, string Method, string Route, int StatusCode, string CorrelationId, DateTimeOffset OccurredAtUtc);
