using Chess.Application.Abstractions;
using Chess.Domain.Identity;
using Microsoft.Extensions.Options;

namespace Chess.Api.Infrastructure;

internal sealed class BootstrapAdminService(
    IServiceScopeFactory scopeFactory,
    IHostEnvironment environment,
    IOptions<BootstrapAdminOptions> options,
    ILogger<BootstrapAdminService> logger) : BackgroundService
{
    private static readonly Action<ILogger, Exception?> LogAdministratorCreated =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1100, "BootstrapAdministratorCreated"),
            "Created the local bootstrap administrator account.");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!environment.IsDevelopment() || string.IsNullOrWhiteSpace(options.Value.Email) || string.IsNullOrWhiteSpace(options.Value.Password))
        {
            return;
        }

        using var scope = scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IIdentityStore>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var passwordService = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        var normalizedEmail = options.Value.Email.Trim().ToUpperInvariant();
        var existing = await store.FindUserByEmailAsync(normalizedEmail, stoppingToken);
        if (existing is not null)
        {
            existing.AddRole(SystemRole.Administrator, clock.UtcNow);
            await store.SaveChangesAsync(stoppingToken);
            return;
        }

        var user = UserAccount.Create(options.Value.Email, options.Value.DisplayName, clock.UtcNow);
        user.AddRole(SystemRole.Administrator, clock.UtcNow);
        user.SetPasswordHash(passwordService.Hash(user, options.Value.Password), clock.UtcNow);
        await store.AddUserAsync(user, stoppingToken);
        await store.SaveChangesAsync(stoppingToken);
        LogAdministratorCreated(logger, null);
    }
}
