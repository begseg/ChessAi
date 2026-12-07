using Chess.Domain.Academy;
using Chess.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Chess.Infrastructure.Persistence;

public sealed class AccountActivationExpiryWorker(IServiceScopeFactory scopeFactory, IClock clock, ILogger<AccountActivationExpiryWorker> logger) : BackgroundService
{
    private static readonly Action<ILogger, Exception?> RestorationFailed = LoggerMessage.Define(LogLevel.Error, new EventId(4301, "AccountReactivationFailed"), "Account reactivation worker failed.");
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        await RestoreExpiredAsync(stoppingToken);
        while (await timer.WaitForNextTickAsync(stoppingToken)) await RestoreExpiredAsync(stoppingToken);
    }

    internal async Task RestoreExpiredAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChessDbContext>();
            var users = await db.Users.Where(user => !user.IsActive && user.ReactivateAtUtc != null && user.ReactivateAtUtc <= clock.UtcNow).ToListAsync(ct);
            foreach (var user in users)
            {
                user.SetActive(true, clock.UtcNow);
                var notification = UserNotification.Create(user.Id, "identity.account_reactivated", "Cuenta reactivada", "La vigencia de tu suspensión terminó y tu cuenta fue reactivada.", null, clock.UtcNow);
                db.UserNotifications.Add(notification); db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, clock.UtcNow));
            }
            if (users.Count > 0) await db.SaveChangesAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception exception) { RestorationFailed(logger, exception); }
    }
}
