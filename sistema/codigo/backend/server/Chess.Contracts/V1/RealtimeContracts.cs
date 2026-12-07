namespace Chess.Contracts.V1;

public sealed record RealtimeEventEnvelope<T>(string EventName, int Version, string EventId, DateTimeOffset OccurredAtUtc, T Payload);

public static class RealtimeEventEnvelope
{
    public const int CurrentVersion = 1;

    public static RealtimeEventEnvelope<T> Create<T>(string eventName, string eventId, T payload, DateTimeOffset occurredAtUtc) =>
        new(eventName, CurrentVersion, eventId, occurredAtUtc, payload);
}
