using Chess.Contracts.V1;
using Chess.Domain.Games;
using Chess.Domain.Backoffice;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[Route("api/v1/game-variants")]
public sealed class GameVariantsController(ChessDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyCollection<GameVariantDto>> List(CancellationToken ct)
    {
        var configured = await db.GameVariantCatalogs.AsNoTracking().ToDictionaryAsync(item => item.Code, item => item.Status, StringComparer.OrdinalIgnoreCase, ct);
        return GameVariants.Catalog
        .Where(item => item.IsActive && (configured.Count == 0 || configured.GetValueOrDefault(item.Code) == PublicationStatus.Active))
        .Select(item => new GameVariantDto(item.Code, item.Name, item.Description, item.IsActive, item.IsRulesComplete, item.SupportsChallenges, item.SupportsMatchmaking, item.IsRated))
        .ToArray();
    }
}
