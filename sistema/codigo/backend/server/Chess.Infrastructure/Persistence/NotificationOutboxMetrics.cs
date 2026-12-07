using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Chess.Infrastructure.Persistence;

internal sealed class NotificationOutboxMetrics
{
    private readonly Counter<long> _deliveries;
    private readonly Histogram<double> _publishDurationMilliseconds;

    public NotificationOutboxMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("ChessFace.Notifications");
        _deliveries = meter.CreateCounter<long>("chess.notification.outbox.deliveries", unit: "{delivery}", description: "Notification outbox publish attempts completed.");
        _publishDurationMilliseconds = meter.CreateHistogram<double>("chess.notification.outbox.publish.duration", unit: "ms", description: "Notification outbox publish attempt duration.");
    }

    public void RecordDelivery(string outcome, long elapsedMilliseconds)
    {
        var tags = new TagList { { "outcome", outcome } };
        _deliveries.Add(1, tags);
        _publishDurationMilliseconds.Record(elapsedMilliseconds, tags);
    }
}
