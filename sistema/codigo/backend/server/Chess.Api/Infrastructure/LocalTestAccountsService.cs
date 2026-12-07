using Chess.Application.Abstractions;
using Chess.Domain.Identity;
using Microsoft.Extensions.Options;

namespace Chess.Api.Infrastructure;

internal sealed class LocalTestAccountsService(
    IServiceScopeFactory scopeFactory,
    IHostEnvironment environment,
    IOptions<LocalTestAccountsOptions> options,
    ILogger<LocalTestAccountsService> logger) : BackgroundService
{
    private const string TermsVersion = "chessface-2026-11";

    private static readonly Action<ILogger, int, Exception?> LogAccountsCreated = LoggerMessage.Define<int>(
        LogLevel.Information,
        new EventId(1101, "LocalTestAccountsCreated"),
        "Created {Count} local QA accounts.");

    private static readonly (string Email, string DisplayName, string UserName, SystemRole[] Roles)[] Accounts =
    [
        ("qa-player@chess.local", "QA Jugador", "qa-player", [SystemRole.Player]),
        ("qa-student@chess.local", "QA Estudiante", "qa-student", [SystemRole.Player, SystemRole.Student]),
        ("qa-teacher@chess.local", "QA Docente", "qa-teacher", [SystemRole.Player, SystemRole.Teacher]),
        ("qa-owner@chess.local", "QA Propietario", "qa-owner", [SystemRole.Player, SystemRole.AcademyOwner]),
        ("qa-admin@chess.local", "QA Administrador", "qa-admin", [SystemRole.Player, SystemRole.Administrator])
    ];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!environment.IsDevelopment() || !options.Value.Enabled || string.IsNullOrWhiteSpace(options.Value.Password)) return;

        using var scope = scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IIdentityStore>();
        var clock = scope.ServiceProvider.GetRequiredService<IClock>();
        var passwords = scope.ServiceProvider.GetRequiredService<IPasswordService>();
        var created = 0;

        foreach (var account in Accounts)
        {
            var user = await store.FindUserByEmailAsync(account.Email.ToUpperInvariant(), stoppingToken);
            if (user is null)
            {
                var now = clock.UtcNow;
                user = UserAccount.Create(account.Email, account.DisplayName, now, account.UserName);
                user.AcceptTerms(TermsVersion, now);
                user.SetPasswordHash(passwords.Hash(user, options.Value.Password), now);
                await store.AddUserAsync(user, stoppingToken);
                created++;
            }

            foreach (var role in account.Roles) user.AddRole(role, clock.UtcNow);
        }

        await store.SaveChangesAsync(stoppingToken);
        if (created > 0) LogAccountsCreated(logger, created, null);
    }
}
