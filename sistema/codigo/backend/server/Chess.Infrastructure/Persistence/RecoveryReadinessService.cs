using System.Data;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class RecoveryReadinessService(ChessDbContext db) : IRecoveryReadinessService
{
    public async Task<AdminRecoveryReadinessDto> GetAsync(CancellationToken cancellationToken)
    {
        var canConnect = await db.Database.CanConnectAsync(cancellationToken);
        if (!canConnect)
        {
            return new AdminRecoveryReadinessDto(false, false, false, false, false,
                ["La verificación de recuperación no está disponible."]);
        }

        var isSqlServer = db.Database.IsSqlServer();
        var isLocalDatabase = isSqlServer && string.Equals(db.Database.GetDbConnection().Database, "chess_local", StringComparison.OrdinalIgnoreCase);
        var pendingMigrations = db.Database.IsRelational() && (await db.Database.GetPendingMigrationsAsync(cancellationToken)).Any();
        var canCreateTemporaryDatabase = false;
        // The readiness endpoint is exercised with the lightweight integration provider too.
        // The permission function is specific to SQL Server, so never send it to another
        // provider merely to answer a read-only readiness query.
        if (isSqlServer)
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            try
            {
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = "SELECT CAST(ISNULL(HAS_PERMS_BY_NAME(NULL, NULL, 'CREATE ANY DATABASE'), 0) AS int)";
                var scalar = await command.ExecuteScalarAsync(cancellationToken);
                canCreateTemporaryDatabase = Convert.ToInt32(scalar, System.Globalization.CultureInfo.InvariantCulture) == 1;
            }
            finally
            {
                await db.Database.CloseConnectionAsync();
            }
        }

        var reasons = new List<string>();
        if (!isLocalDatabase) reasons.Add("El entorno no está habilitado para el drill de recuperación local.");
        if (pendingMigrations) reasons.Add("Hay mantenimiento pendiente antes de validar recuperación.");
        if (!canCreateTemporaryDatabase) reasons.Add("El entorno no tiene la capacidad requerida para el drill de recuperación.");

        return new AdminRecoveryReadinessDto(true, isLocalDatabase, pendingMigrations, canCreateTemporaryDatabase, reasons.Count == 0, reasons);
    }
}
