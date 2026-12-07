using Chess.Contracts.V1;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Chess.Api.Controllers;

[ApiController, ApiExplorerSettings(IgnoreApi = true), Authorize(Policy = ChessAuthorizationPolicies.TechnicalOperations), Route("api/v1/admin/system/database-schema")]
public sealed class AdminDatabaseSchemaController(ChessDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<DatabaseSchemaStatusDto> Get(CancellationToken ct)
    {
        var relational = db.Database.IsRelational();
        var canConnect = relational && await db.Database.CanConnectAsync(ct);
        var appliedCount = relational ? (await db.Database.GetAppliedMigrationsAsync(ct)).Count() : 0;
        var pendingCount = relational ? (await db.Database.GetPendingMigrationsAsync(ct)).Count() : 0;
        // Aggregate readiness only: provider, connection details and migration
        // identifiers are infrastructure internals and not diagnostic payloads.
        return new DatabaseSchemaStatusDto(canConnect, relational, appliedCount, pendingCount);
    }
}
