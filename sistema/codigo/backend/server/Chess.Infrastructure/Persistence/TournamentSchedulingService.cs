using Chess.Application.Abstractions;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class TournamentSchedulingService(
    ChessDbContext db,
    IClock clock,
    ITournamentOperationsService swiss,
    IArenaTournamentService arena) : ITournamentSchedulingService
{
    public async Task<int> StartDueAsync(CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var candidates = await db.Tournaments.AsNoTracking()
            .Where(item => item.Status == TournamentStatus.Scheduled && item.StartsAtUtc <= now && item.EndsAtUtc > now)
            .OrderBy(item => item.StartsAtUtc)
            .Take(100)
            .Select(item => new
            {
                item.Id,
                item.Type,
                item.MinimumPlayers,
                RegisteredPlayers = db.TournamentParticipants.Count(participant => participant.TournamentId == item.Id),
                ActivePlayers = db.TournamentParticipants.Count(participant => participant.TournamentId == item.Id && participant.Status == PublicationStatus.Active)
            })
            .ToArrayAsync(cancellationToken);

        var started = 0;
        foreach (var candidate in candidates)
        {
            if (candidate.RegisteredPlayers < candidate.MinimumPlayers || candidate.ActivePlayers < 2) continue;
            try
            {
                if (string.Equals(candidate.Type, "Arena", StringComparison.OrdinalIgnoreCase))
                    await arena.StartAsync(candidate.Id, Guid.Empty, cancellationToken);
                else if (string.Equals(candidate.Type, "Swiss", StringComparison.OrdinalIgnoreCase))
                    await swiss.StartAsync(candidate.Id, Guid.Empty, cancellationToken);
                else
                    continue;
                started++;
            }
            catch (DomainException exception) when (exception.Code is
                "tournament.not_enough_players" or
                "tournament.cannot_start" or
                "tournament.start_not_due" or
                "tournament.schedule_closed")
            {
                // A registration or administrator action may race this bounded scan.
                // The next tick re-reads durable state instead of forcing a transition.
                db.ChangeTracker.Clear();
            }
        }

        return started;
    }
}
