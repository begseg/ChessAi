using Chess.Application.Abstractions;

namespace Chess.Api.Infrastructure;

internal sealed class TournamentScheduleDispatcher(
    IServiceScopeFactory scopeFactory,
    ILogger<TournamentScheduleDispatcher> logger) : BackgroundService
{
    private static readonly Action<ILogger, int, Exception?> LogStarted = LoggerMessage.Define<int>(
        LogLevel.Information,
        new EventId(3410, "ScheduledTournamentsStarted"),
        "Started {TournamentCount} tournaments whose scheduled time was reached.");
    private static readonly Action<ILogger, Exception?> LogFailure = LoggerMessage.Define(
        LogLevel.Error,
        new EventId(3411, "TournamentScheduleDispatchFailed"),
        "Could not process scheduled tournament starts.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await DispatchSafeAsync(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken)) await DispatchSafeAsync(stoppingToken);
    }

    private async Task DispatchSafeAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var started = await scope.ServiceProvider.GetRequiredService<ITournamentSchedulingService>().StartDueAsync(cancellationToken);
            if (started > 0) LogStarted(logger, started, null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception) { LogFailure(logger, exception); }
    }
}
