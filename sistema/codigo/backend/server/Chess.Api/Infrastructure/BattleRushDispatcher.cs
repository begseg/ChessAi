using Chess.Application.Abstractions;

namespace Chess.Api.Infrastructure;

internal sealed class BattleRushDispatcher(IServiceScopeFactory scopeFactory, ILogger<BattleRushDispatcher> logger) : BackgroundService
{
    private static readonly Action<ILogger, int, Exception?> LogExpired = LoggerMessage.Define<int>(LogLevel.Information, new EventId(2101, "BattleRushExpired"), "Finished {BattleCount} expired Battle Rush games.");
    private static readonly Action<ILogger, int, Exception?> LogRushExpired = LoggerMessage.Define<int>(LogLevel.Information, new EventId(2103, "RushExpired"), "Finished {RushCount} expired Rush sessions.");
    private static readonly Action<ILogger, Exception?> LogFailure = LoggerMessage.Define(LogLevel.Error, new EventId(2102, "BattleRushExpiryFailed"), "Could not expire Battle Rush games.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var training = scope.ServiceProvider.GetRequiredService<ITrainingService>();
                var expired = await training.ExpireBattlesAsync(stoppingToken);
                if (expired > 0) LogExpired(logger, expired, null);
                var rushExpired = await training.ExpireRushesAsync(stoppingToken);
                if (rushExpired > 0) LogRushExpired(logger, rushExpired, null);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception exception) { LogFailure(logger, exception); }
        }
    }
}
