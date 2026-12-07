using Chess.Contracts.V1;

namespace Chess.Api.IntegrationTests;

public sealed class RealtimeEventEnvelopeTests
{
    [Fact]
    public void Create_UsesTheCurrentVersionAndPreservesTheStableEventIdentity()
    {
        var occurredAt = new DateTimeOffset(2026, 11, 3, 4, 30, 0, TimeSpan.Zero);
        var payload = new { Revision = 8 };

        var envelope = RealtimeEventEnvelope.Create("game.updated", "game:abc:8", payload, occurredAt);

        Assert.Equal("game.updated", envelope.EventName);
        Assert.Equal(1, envelope.Version);
        Assert.Equal("game:abc:8", envelope.EventId);
        Assert.Equal(occurredAt, envelope.OccurredAtUtc);
        Assert.Same(payload, envelope.Payload);
    }
}
