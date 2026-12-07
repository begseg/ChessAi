using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Chess.Api.Infrastructure;

/// <summary>
/// Creates the EF model without starting the HTTP host or its background/realtime services.
/// This is deliberately design-time-only: connection values stay in local configuration or
/// user secrets and are never written to migrations, logs, or source control.
/// </summary>
public sealed class ChessDbContextDesignTimeFactory : IDesignTimeDbContextFactory<ChessDbContext>
{
    public ChessDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddUserSecrets<Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("ChessDatabase")
            ?? throw new InvalidOperationException(
                "ConnectionStrings:ChessDatabase is required to create an EF design-time context.");

        var options = new DbContextOptionsBuilder<ChessDbContext>()
            .UseSqlServer(connectionString, sql =>
            {
                sql.MigrationsAssembly(typeof(ChessDbContext).Assembly.FullName);
                sql.CommandTimeout(600);
            })
            .Options;

        return new ChessDbContext(options);
    }
}
