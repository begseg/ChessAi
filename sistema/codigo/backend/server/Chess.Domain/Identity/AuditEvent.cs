namespace Chess.Domain.Identity;

public sealed class AuditEvent
{
    private AuditEvent() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ActorUserId { get; private set; }
    public string Method { get; private set; } = string.Empty;
    public string Route { get; private set; } = string.Empty;
    public int StatusCode { get; private set; }
    public string CorrelationId { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public static AuditEvent Create(Guid actorUserId, string? method, string? route, int statusCode, string? correlationId, DateTimeOffset occurredAtUtc)
    {
        var normalizedMethod = (method ?? string.Empty).Trim().ToUpperInvariant(); var normalizedRoute = (route ?? string.Empty).Trim(); var normalizedCorrelation = (correlationId ?? string.Empty).Trim();
        if (actorUserId == Guid.Empty || normalizedMethod.Length is < 3 or > 10 || normalizedRoute.Length is < 1 or > 500 || statusCode is < 100 or > 599 || normalizedCorrelation.Length > 100)
            throw new Common.DomainException("audit.invalid", "The audit event is invalid.");
        return new AuditEvent { ActorUserId = actorUserId, Method = normalizedMethod, Route = normalizedRoute, StatusCode = statusCode, CorrelationId = normalizedCorrelation, OccurredAtUtc = occurredAtUtc };
    }
}
