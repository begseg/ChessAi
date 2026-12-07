using Chess.Application.Abstractions;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class GameConfigurationPolicy(ChessDbContext db) : IGameConfigurationPolicy
{
    public async Task EnsureActiveVariantAsync(string variant, CancellationToken cancellationToken)
    {
        var code = variant.Trim().ToLowerInvariant();
        if (!await db.GameVariantCatalogs.AsNoTracking().AnyAsync(item => item.Code == code && item.Status == PublicationStatus.Active, cancellationToken))
            throw new DomainException("game.variant_inactive", "The selected chess variant is not available.");
    }

    public async Task EnsureActiveTimeControlAsync(string timeControl, CancellationToken cancellationToken)
    {
        var parts = timeControl.Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out var minutes) || !int.TryParse(parts[1], out var increment))
            return; // Static request validation owns the malformed-value error contract.

        var exists = await (
            from timeControlCatalog in db.GameTimeControls.AsNoTracking()
            join mode in db.GameModes.AsNoTracking() on timeControlCatalog.ModeId equals mode.Id
            where timeControlCatalog.InitialMinutes == minutes && timeControlCatalog.IncrementSeconds == increment
                && timeControlCatalog.Status == PublicationStatus.Active && mode.Status == PublicationStatus.Active
            select timeControlCatalog.Id).AnyAsync(cancellationToken);
        if (!exists)
            throw new DomainException("game.time_control_inactive", "The selected time control is not available.");
    }
}
