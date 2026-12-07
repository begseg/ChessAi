using Chess.Application.Games;
using Chess.Domain.Common;
using Chess.Domain.Games;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chess.Api.Infrastructure;

internal sealed class GameClockDispatcher(IServiceScopeFactory scopeFactory, ILogger<GameClockDispatcher> logger) : BackgroundService
{
    private static readonly Action<ILogger, int, Exception?> ClockDispatchFailed = LoggerMessage.Define<int>(
        LogLevel.Warning,
        new EventId(3301, "GameClockDispatchFailed"),
        "The game-clock dispatcher could not process {GameCount} active games.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // A process restart must not add a two-second blind window to clocks that
        // already expired while the host was down. The game aggregate still makes
        // the timeout decision from its durable clock snapshot.
        await DispatchSafeAsync(stoppingToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await DispatchSafeAsync(stoppingToken);
        }
    }

    private async Task DispatchSafeAsync(CancellationToken cancellationToken)
    {
        try { await ExpireActiveGamesAsync(cancellationToken); }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception) { ClockDispatchFailed(logger, 100, exception); }
    }

    private async Task ExpireActiveGamesAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
        var gameIds = await db.Games.AsNoTracking()
            .Where(game => game.Status == GameStatus.Active)
            .OrderBy(game => game.ClockStartedAtUtc)
            .Select(game => game.Id)
            .Take(100)
            .ToArrayAsync(cancellationToken);
        var games = scope.ServiceProvider.GetRequiredService<GameService>();
        foreach (var gameId in gameIds)
        {
            try { await games.ExpireIfRequiredAsync(gameId, cancellationToken); }
            catch (DomainException exception) when (exception.Code == "game.concurrent_update")
            {
                // Another node/player already persisted the authoritative game state.
            }
        }
    }
}
