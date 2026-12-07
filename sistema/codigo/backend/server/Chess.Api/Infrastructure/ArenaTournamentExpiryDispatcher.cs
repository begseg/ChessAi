using Chess.Application.Abstractions;

namespace Chess.Api.Infrastructure;

internal sealed class ArenaTournamentExpiryDispatcher(IServiceScopeFactory scopeFactory, ILogger<ArenaTournamentExpiryDispatcher> logger) : BackgroundService
{
    private static readonly Action<ILogger, int, Exception?> LogExpired = LoggerMessage.Define<int>(LogLevel.Information, new EventId(3401, "ArenaTournamentExpired"), "Finished {TournamentCount} expired Arena tournaments.");
    private static readonly Action<ILogger, int, Exception?> LogInactiveLobby = LoggerMessage.Define<int>(LogLevel.Information, new EventId(3403, "ArenaLobbyExpired"), "Removed {ParticipantCount} inactive Arena lobby presences.");
    private static readonly Action<ILogger, Exception?> LogFailure = LoggerMessage.Define(LogLevel.Error, new EventId(3402, "ArenaTournamentExpiryFailed"), "Could not expire Arena tournaments.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IArenaTournamentService>();
                var expired = await service.ExpireEndedAsync(stoppingToken);
                var inactive = await service.ExpireInactiveLobbiesAsync(stoppingToken);
                if (expired > 0) LogExpired(logger, expired, null);
                if (inactive > 0) LogInactiveLobby(logger, inactive, null);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
            catch (Exception exception) { LogFailure(logger, exception); }
        }
    }
}
