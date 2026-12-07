using System.Data;
using Chess.Application.Games;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class MatchmakingStore(ChessDbContext dbContext) : IMatchmakingStore
{
    private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private const int InitialRating = PlayerRating.InitialRating;
    private const int InitialMaximumRatingDifference = 100;
    private const int RatingDifferenceExpansionPerMinute = 50;
    private const int MaximumRatingDifference = 400;

    public Task<MatchmakingJoinResult> JoinOrMatchAsync(Guid userId, string timeControl, string variant, long initialTimeMs, int? minimumRatingDelta, int? maximumRatingDelta, DateTimeOffset now, CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => JoinOrMatchCoreAsync(userId, timeControl, variant, initialTimeMs, minimumRatingDelta, maximumRatingDelta, now, cancellationToken), cancellationToken);

    private async Task<MatchmakingJoinResult> JoinOrMatchCoreAsync(Guid userId, string timeControl, string variant, long initialTimeMs, int? minimumRatingDelta, int? maximumRatingDelta, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await using var transaction = dbContext.Database.IsRelational()
            ? await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        try
        {
            var mine = await dbContext.GameMatchmakingTickets
                .Where(ticket => ticket.UserId == userId)
                .OrderByDescending(ticket => ticket.CreatedAtUtc)
                .FirstOrDefaultAsync(cancellationToken);

            if (mine is not null)
            {
                if (mine.Status == GameMatchmakingTicketStatus.Matched && mine.GameId is Guid gameId && await dbContext.Games.AnyAsync(game => game.Id == gameId && game.Status == GameStatus.Active, cancellationToken))
                {
                    if (transaction is not null) await transaction.CommitAsync(cancellationToken);
                    return new MatchmakingJoinResult(mine, null);
                }

                if (mine.Status == GameMatchmakingTicketStatus.Queued)
                {
                    mine.Expire(now);
                    if (mine.IsQueuedAt(now))
                    {
                        await dbContext.SaveChangesAsync(cancellationToken);
                        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
                        return new MatchmakingJoinResult(mine, null);
                    }
                }
            }

            if (await dbContext.Games.AnyAsync(game => game.Status == GameStatus.Active && (game.WhitePlayerId == userId || game.BlackPlayerId == userId), cancellationToken))
                throw new DomainException("matchmaking.player_busy", "Finish or resign your active game before looking for another opponent.");

            // Legacy keeps a separate Elo context for each rhythm.  Queue matching must
            // use that same context, otherwise a bullet result would incorrectly affect a
            // rapid pairing range.  The base rating is only a compatibility fallback for
            // accounts that have not played in this context yet.
            var ratingTypeCode = GetRatingTypeCode(timeControl);
            var contextualUserRating = await dbContext.PlayerRatingContexts
                .Where(rating => rating.UserId == userId && rating.TypeCode == ratingTypeCode)
                .Select(rating => (int?)rating.Rating)
                .SingleOrDefaultAsync(cancellationToken);
            var userRating = contextualUserRating
                ?? await dbContext.PlayerRatings.Where(rating => rating.UserId == userId).Select(rating => (int?)rating.Rating).SingleOrDefaultAsync(cancellationToken)
                ?? InitialRating;
            var minimumRating = minimumRatingDelta is null ? (int?)null : Math.Max(0, userRating + minimumRatingDelta.Value);
            var maximumRating = maximumRatingDelta is null ? (int?)null : Math.Min(4000, userRating + maximumRatingDelta.Value);

            var candidateTickets = await dbContext.GameMatchmakingTickets
                .Where(ticket => ticket.UserId != userId && ticket.TimeControl == timeControl && ticket.Variant == variant && ticket.Status == GameMatchmakingTicketStatus.Queued && ticket.ExpiresAtUtc > now && dbContext.Users.Any(user => user.Id == ticket.UserId && user.IsActive))
                .Where(ticket => !dbContext.Games.Any(game => game.Status == GameStatus.Active && (game.WhitePlayerId == ticket.UserId || game.BlackPlayerId == ticket.UserId)))
                .Select(ticket => new
                {
                    Ticket = ticket,
                    Rating = dbContext.PlayerRatingContexts
                        .Where(rating => rating.UserId == ticket.UserId && rating.TypeCode == ratingTypeCode)
                        .Select(rating => (int?)rating.Rating)
                        .FirstOrDefault()
                        ?? dbContext.PlayerRatings
                            .Where(rating => rating.UserId == ticket.UserId)
                            .Select(rating => (int?)rating.Rating)
                            .FirstOrDefault()
                })
                .OrderBy(candidate => candidate.Ticket.CreatedAtUtc)
                .Take(100)
                .ToListAsync(cancellationToken);
            var opponentTicket = candidateTickets
                .FirstOrDefault(candidate => IsRatingCompatible(userRating, minimumRating, maximumRating, now, candidate.Rating ?? InitialRating, candidate.Ticket))
                ?.Ticket;

            var ticket = GameMatchmakingTicket.Create(userId, timeControl, variant, now, now.AddMinutes(5), minimumRating, maximumRating);
            Game? game = null;
            if (opponentTicket is not null)
            {
                game = Game.Create(opponentTicket.UserId, userId, variant, timeControl, initialTimeMs, InitialFen, now, origin: "Matchmaking");
                opponentTicket.Match(game.Id, now);
                ticket.Match(game.Id, now);
                await dbContext.Games.AddAsync(game, cancellationToken);
                await dbContext.ActiveGameParticipants.AddRangeAsync(
                    ActiveGameParticipant.Create(game.Id, game.WhitePlayerId, game.CreatedAtUtc),
                    ActiveGameParticipant.Create(game.Id, game.BlackPlayerId, game.CreatedAtUtc));
                var notification = UserNotification.Create(opponentTicket.UserId, "game.matchmaking_matched", "Rival encontrado", "Tu partida rápida está lista para jugar.", $"/jugar/partidas/{game.Id}", now);
                dbContext.UserNotifications.Add(notification);
                dbContext.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, now));
            }

            await dbContext.GameMatchmakingTickets.AddAsync(ticket, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return new MatchmakingJoinResult(ticket, game);
        }
        catch (DbUpdateConcurrencyException)
        {
            if (transaction is not null) await transaction.RollbackAsync(cancellationToken);
            throw new DomainException("matchmaking.concurrent_update", "The matchmaking queue changed while it was being processed. Retry the request.");
        }
        catch (DbUpdateException exception) when (exception.InnerException?.Message.Contains("GameMatchmakingTickets", StringComparison.OrdinalIgnoreCase) == true)
        {
            if (transaction is not null) await transaction.RollbackAsync(cancellationToken);
            throw new DomainException("matchmaking.concurrent_update", "The matchmaking queue changed while it was being processed. Retry the request.");
        }
        catch (DbUpdateException exception) when (exception.ToString().Contains("IX_ActiveGameParticipants_UserId", StringComparison.OrdinalIgnoreCase))
        {
            if (transaction is not null) await transaction.RollbackAsync(cancellationToken);
            throw new DomainException("matchmaking.player_busy", "Finish or resign your active game before looking for another opponent.");
        }
    }

    public Task<GameMatchmakingTicket?> FindLatestForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.GameMatchmakingTickets
            .Where(ticket => ticket.UserId == userId)
            .OrderByDescending(ticket => ticket.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try { await dbContext.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException)
        {
            // The caller may intentionally re-read the durable queue state after a collision.
            // Detach the stale optimistic-concurrency snapshot so that query is not served from
            // the current DbContext's tracker.
            dbContext.ChangeTracker.Clear();
            throw new DomainException("matchmaking.concurrent_update", "The matchmaking request changed while it was being processed.");
        }
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await operation(); }
            catch (Exception exception) when (dbContext.Database.IsSqlServer() && FindSqlException(exception)?.Number == 1205 && attempt < maximumAttempts)
            {
                dbContext.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), cancellationToken);
            }
        }
    }

    private static SqlException? FindSqlException(Exception exception) => exception switch
    {
        SqlException sqlException => sqlException,
        _ when exception.InnerException is not null => FindSqlException(exception.InnerException),
        _ => null
    };

    // A ticket that has waited longer can accept a wider local Elo range. This keeps
    // the first minute strict while preventing a short queue from becoming stranded.
    private static bool IsRatingCompatible(int userRating, int? minimumRating, int? maximumRating, DateTimeOffset now, int candidateRating, GameMatchmakingTicket candidate) =>
        (minimumRating is null || candidateRating >= minimumRating) &&
        (maximumRating is null || candidateRating <= maximumRating) &&
        (candidate.MinimumRating is null || userRating >= candidate.MinimumRating) &&
        (candidate.MaximumRating is null || userRating <= candidate.MaximumRating) &&
        Math.Abs(candidateRating - userRating) <= AllowedRatingDifference(candidate.CreatedAtUtc, now);

    private static int AllowedRatingDifference(DateTimeOffset queuedAtUtc, DateTimeOffset now)
    {
        var waitedWholeMinutes = Math.Max(0, (int)Math.Floor((now - queuedAtUtc).TotalMinutes));
        return Math.Min(MaximumRatingDifference, InitialMaximumRatingDifference + (waitedWholeMinutes * RatingDifferenceExpansionPerMinute));
    }

    private static string GetRatingTypeCode(string timeControl)
    {
        var pieces = timeControl.Split('+', 2);
        var minutes = int.TryParse(pieces[0], out var parsedMinutes) ? parsedMinutes : 0;
        var increment = pieces.Length == 2 && int.TryParse(pieces[1], out var parsedIncrement) ? parsedIncrement : 0;
        var estimatedSeconds = (minutes * 60) + (increment * 40);
        return estimatedSeconds <= 179 ? "3" : estimatedSeconds <= 479 ? "1" : estimatedSeconds <= 1499 ? "2" : "4";
    }
}
