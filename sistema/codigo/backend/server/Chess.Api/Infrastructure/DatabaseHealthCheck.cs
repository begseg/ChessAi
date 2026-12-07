using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Chess.Api.Infrastructure;

internal sealed class DatabaseHealthCheck(ChessDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Database.CanConnectAsync(cancellationToken))
        {
            return HealthCheckResult.Unhealthy("SQL Server is not reachable.");
        }

        // The integration host deliberately uses EF's non-relational InMemory provider.
        // There is no migration history in that provider, so only a relational runtime can
        // assert that the database schema is ready for this application version.
        if (!dbContext.Database.IsRelational())
        {
            return HealthCheckResult.Healthy("The non-relational test database is reachable.");
        }

        var pendingMigrations = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
        var pending = pendingMigrations.ToArray();
        return pending.Length == 0
            ? HealthCheckResult.Healthy("SQL Server is reachable and the EF schema is current.")
            : HealthCheckResult.Unhealthy(
                "SQL Server is reachable but EF migrations are pending.",
                data: new Dictionary<string, object> { ["pendingMigrationCount"] = pending.Length });
    }
}
