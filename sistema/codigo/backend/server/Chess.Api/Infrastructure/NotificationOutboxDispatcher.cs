using Chess.Application.Abstractions;

namespace Chess.Api.Infrastructure;

internal sealed class NotificationOutboxDispatcher(IServiceScopeFactory scopes, ILogger<NotificationOutboxDispatcher> logger) : BackgroundService
{
    private static readonly Action<ILogger, Exception?> LogLoopFailure = LoggerMessage.Define(LogLevel.Error, new EventId(1100, "NotificationOutboxLoopFailure"), "Notification outbox dispatch loop failed.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Recovery is durable: after a host restart, eligible notifications must not wait for
        // the normal polling interval before their lease/retry state is evaluated again.
        await DispatchSafeAsync(stoppingToken);
        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            await DispatchSafeAsync(stoppingToken);
        }
    }

    private async Task DispatchSafeAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            _ = await scope.ServiceProvider.GetRequiredService<INotificationOutboxDeliveryService>().DispatchBatchAsync(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
        catch (Exception exception) { LogLoopFailure(logger, exception); }
    }

}
