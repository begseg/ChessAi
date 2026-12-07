namespace Chess.Application.Abstractions;

public interface INotificationOutboxDeliveryService
{
    Task<int> DispatchBatchAsync(CancellationToken ct);
}
