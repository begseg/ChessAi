using Chess.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Persistence;

public sealed class ClassroomRecordingRetentionWorker(IServiceScopeFactory scopeFactory, ILogger<ClassroomRecordingRetentionWorker> logger, IOptions<ClassroomRecordingRetentionOptions> options) : BackgroundService
{
    private static readonly Action<ILogger, int, Exception?> RetentionApplied = LoggerMessage.Define<int>(LogLevel.Information, new EventId(4201, "ClassroomRecordingRetentionApplied"), "Removed {Count} expired classroom recordings from local retention.");
    private static readonly Action<ILogger, Exception?> RetentionFailed = LoggerMessage.Define(LogLevel.Error, new EventId(4202, "ClassroomRecordingRetentionFailed"), "Classroom recording retention cleanup failed.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(options.Value.CleanupIntervalHours));
        await RemoveExpiredSafelyAsync(stoppingToken);
        while (await timer.WaitForNextTickAsync(stoppingToken))
            await RemoveExpiredSafelyAsync(stoppingToken);
    }

    private async Task RemoveExpiredSafelyAsync(CancellationToken ct)
    {
        try { await RemoveExpiredAsync(ct); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception exception) { RetentionFailed(logger, exception); }
    }

    internal async Task RemoveExpiredAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var removed = await scope.ServiceProvider.GetRequiredService<IClassroomRecordingRetentionService>().PurgeExpiredAsync(ct);
        if (removed > 0) RetentionApplied(logger, removed, null);
    }
}
