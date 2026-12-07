using System.Data.Common;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

const string connectionVariable = "CHESS_LOCAL_MIGRATOR_CONNECTION";
var apply = args.Contains("--apply", StringComparer.OrdinalIgnoreCase);
var connectionString = Environment.GetEnvironmentVariable(connectionVariable);
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException($"{connectionVariable} is required.");
}

var connection = new DbConnectionStringBuilder { ConnectionString = connectionString };
var catalog = connection.TryGetValue("Initial Catalog", out var initialCatalog) ? initialCatalog : connection.TryGetValue("Database", out var database) ? database : null;
if (!string.Equals(catalog?.ToString(), "chess_local", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException($"This migrator only accepts the writable chess_local database. Connection keys detected: {string.Join(',', connection.Keys.Cast<string>())}.");
}

var options = new DbContextOptionsBuilder<ChessDbContext>()
    .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(ChessDbContext).Assembly.FullName))
    .Options;
await using var db = new ChessDbContext(options);
var known = db.Database.GetMigrations().ToArray();
var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
var migrations = db.GetService<IMigrationsAssembly>();
var latest = migrations.CreateMigration(migrations.Migrations.Last().Value, db.Database.ProviderName!);
var targetModel = db.GetService<IModelRuntimeInitializer>().Initialize(latest.TargetModel, designTime: true);
var currentModel = db.GetService<IDesignTimeModel>().Model;
var modelDifferences = db.GetService<IMigrationsModelDiffer>().GetDifferences(targetModel.GetRelationalModel(), currentModel.GetRelationalModel()).Select(item => item switch
{
    AddColumnOperation operation => $"AddColumn:{operation.Schema}.{operation.Table}.{operation.Name}",
    CreateIndexOperation operation => $"CreateIndex:{operation.Schema}.{operation.Table}.{operation.Name}",
    AddForeignKeyOperation operation => $"AddForeignKey:{operation.Schema}.{operation.Table}.{operation.Name}",
    _ => item.GetType().Name
}).ToArray();
if (!apply)
{
    Console.WriteLine($"{{\"database\":\"chess_local\",\"knownCount\":{known.Length},\"pendingCount\":{pending.Length},\"pending\":[{string.Join(',', pending.Select(item => $"\"{item}\""))}],\"modelDifferenceCount\":{modelDifferences.Length},\"modelDifferences\":[{string.Join(',', modelDifferences.Select(item => $"\"{item}\""))}]}}");
    return;
}

if (modelDifferences.Length != 0)
{
    throw new InvalidOperationException($"The latest EF migration target model does not match ChessDbContext: {string.Join(',', modelDifferences)}.");
}

await db.Database.MigrateAsync();
var remaining = (await db.Database.GetPendingMigrationsAsync()).ToArray();
if (remaining.Length != 0)
{
    throw new InvalidOperationException("EF migrations did not reach the expected schema version.");
}

Console.WriteLine("{\"database\":\"chess_local\",\"status\":\"migrations-applied\",\"pendingCount\":0}");
