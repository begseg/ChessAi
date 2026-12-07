using Chess.Application.Abstractions;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Games;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class GameArbitrationService(
    ChessDbContext db,
    IGameStore games,
    IRatingService ratings,
    ITournamentOperationsService tournaments,
    IGameRealtimePublisher realtime,
    IClock clock) : IGameArbitrationService
{
    public async Task<AdminGamePageDto> SearchAsync(string? search, string? status, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(1, page); pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Games.AsNoTracking().AsQueryable();
        if (Enum.TryParse<GameStatus>(status, true, out var parsedStatus)) query = query.Where(item => item.Status == parsedStatus);
        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(game => db.Users.Any(user => user.Id == game.WhitePlayerId && user.DisplayName.Contains(term)) ||
                                        db.Users.Any(user => user.Id == game.BlackPlayerId && user.DisplayName.Contains(term)) ||
                                        game.Variant.Contains(term) || game.TimeControl.Contains(term));
        }
        var total = await query.CountAsync(ct);
        var rows = await query.OrderByDescending(item => item.Status == GameStatus.Active).ThenByDescending(item => item.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize).ToArrayAsync(ct);
        return new AdminGamePageDto(await MapSummariesAsync(rows, ct), total, page, pageSize);
    }

    public async Task<AdminGameDetailDto> GetAsync(Guid gameId, CancellationToken ct) => await MapDetailAsync(await RequiredGameAsync(gameId, ct), ct);

    public Task<AdminGameDetailDto> PauseAsync(Guid gameId, Guid administratorId, string reason, CancellationToken ct) => ExecuteAsync(gameId, administratorId, "Paused", reason, null, static (game, now) => game.PauseClock(now), ct);
    public Task<AdminGameDetailDto> ResumeAsync(Guid gameId, Guid administratorId, string reason, CancellationToken ct) => ExecuteAsync(gameId, administratorId, "Resumed", reason, null, static (game, now) => game.ResumeClock(now), ct);

    public Task<AdminGameDetailDto> ResolveAsync(Guid gameId, Guid administratorId, string result, string reason, CancellationToken ct) =>
        ExecuteAsync(gameId, administratorId, "Resolved", reason, result, (game, now) => game.ResolveAdministratively(result, now), ct);

    public Task<AdminGameDetailDto> ForfeitAsync(Guid gameId, Guid administratorId, Guid losingPlayerId, string reason, CancellationToken ct) =>
        ExecuteAsync(gameId, administratorId, "Forfeit", reason, null, (game, now) =>
        {
            if (losingPlayerId != game.WhitePlayerId && losingPlayerId != game.BlackPlayerId)
                throw new DomainException("game.invalid_forfeit_player", "The forfeiting player must be a game participant.");
            game.ResolveAdministratively(losingPlayerId == game.WhitePlayerId ? "0-1" : "1-0", now, "AdministrativeForfeit");
        }, ct);

    public async Task<AdminGameDetailDto> CancelAsync(Guid gameId, Guid administratorId, string reason, CancellationToken ct)
    {
        if (await games.IsTournamentGameAsync(gameId, ct))
            throw new DomainException("game.tournament_administrative_cancellation_forbidden", "Tournament games must be resolved with a result, never cancelled.");
        return await ExecuteAsync(gameId, administratorId, "Cancelled", reason, null, static (game, now) => game.CancelAdministratively(now), ct);
    }

    private async Task<AdminGameDetailDto> ExecuteAsync(Guid gameId, Guid administratorId, string action, string reason, string? result, Action<Game, DateTimeOffset> operation, CancellationToken ct)
    {
        var game = await RequiredGameAsync(gameId, ct);
        var now = clock.UtcNow;
        operation(game, now);
        if (action == "Forfeit") result = game.Result;
        db.GameArbitrationActions.Add(GameArbitrationAction.Create(gameId, administratorId, action, reason, result, now));
        if (game.Status == GameStatus.Finished)
        {
            await ratings.ApplyCompletedGameAsync(game, ct);
            await tournaments.SettleCompletedGameAsync(game, ct);
        }
        await games.SaveChangesAsync(ct);
        var detail = await MapDetailAsync(game, ct);
        await realtime.PublishUpdatedAsync(await MapGameAsync(game, ct), ct);
        return detail;
    }

    private async Task<Game> RequiredGameAsync(Guid gameId, CancellationToken ct) =>
        await db.Games.Include(item => item.Moves).SingleOrDefaultAsync(item => item.Id == gameId, ct)
        ?? throw new DomainException("game.not_found", "The requested game does not exist.");

    private async Task<IReadOnlyCollection<AdminGameDto>> MapSummariesAsync(Game[] gamesToMap, CancellationToken ct)
    {
        if (gamesToMap.Length == 0) return [];
        var ids = gamesToMap.Select(item => item.Id).ToArray();
        var playerIds = gamesToMap.SelectMany(item => new[] { item.WhitePlayerId, item.BlackPlayerId }).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(item => playerIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.DisplayName, ct);
        var tournaments = await (from pairing in db.TournamentPairings.AsNoTracking()
                                 join tournament in db.Tournaments.AsNoTracking() on pairing.TournamentId equals tournament.Id
                                 where pairing.GameId != null && ids.Contains(pairing.GameId.Value)
                                 select new { GameId = pairing.GameId!.Value, tournament.Name }).ToDictionaryAsync(item => item.GameId, item => item.Name, ct);
        return gamesToMap.Select(game => new AdminGameDto(game.Id, game.WhitePlayerId, game.BlackPlayerId, names.GetValueOrDefault(game.WhitePlayerId, "Jugador eliminado"), names.GetValueOrDefault(game.BlackPlayerId, "Jugador eliminado"), game.Variant, game.TimeControl, game.Status.ToString(), game.IsClockPaused, game.ClockPausedAtUtc, game.ExpectedPly, game.WhiteTimeMs, game.BlackTimeMs, game.Result, game.CreatedAtUtc, game.StartedAtUtc, game.FinishedAtUtc, tournaments.TryGetValue(game.Id, out var tournament), tournament, string.IsNullOrWhiteSpace(game.Origin) ? "Direct" : game.Origin, game.TerminationReason)).ToArray();
    }

    private async Task<AdminGameDetailDto> MapDetailAsync(Game game, CancellationToken ct)
    {
        var summary = (await MapSummariesAsync([game], ct)).Single();
        var actions = await (from item in db.GameArbitrationActions.AsNoTracking()
                             join administrator in db.Users.AsNoTracking() on item.AdministratorUserId equals administrator.Id
                             where item.GameId == game.Id
                             orderby item.CreatedAtUtc descending
                             select new GameArbitrationActionDto(item.Id, item.Action, item.Reason, item.Result, administrator.DisplayName, item.CreatedAtUtc)).ToArrayAsync(ct);
        return new AdminGameDetailDto(summary, game.InitialFen, game.CurrentFen, game.Pgn, game.Moves.OrderBy(item => item.Ply).Select(item => new GameMoveDto(item.Ply, item.PlayerId, item.From, item.To, item.Promotion, item.San, item.FenAfter, item.CreatedAtUtc)).ToArray(), actions);
    }

    private async Task<GameDto> MapGameAsync(Game game, CancellationToken ct)
    {
        var playerIds = new[] { game.WhitePlayerId, game.BlackPlayerId };
        var players = await db.Users.AsNoTracking().Where(item => playerIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, ct);
        var preferences = await db.UserPreferences.AsNoTracking().Where(item => playerIds.Contains(item.UserId))
            .ToDictionaryAsync(item => item.UserId, ct);
        GameParticipantDto participant(Guid playerId)
        {
            if (!players.TryGetValue(playerId, out var player))
                return new GameParticipantDto(playerId, $"Jugador {playerId.ToString("N")[..8]}", null);
            return new GameParticipantDto(playerId, player.DisplayName, player.PublicAvatarUrl);
        }
        var tournament = await (from pairing in db.TournamentPairings.AsNoTracking()
                                join item in db.Tournaments.AsNoTracking() on pairing.TournamentId equals item.Id
                                where pairing.GameId == game.Id
                                select new { item.Id, item.Name }).SingleOrDefaultAsync(ct);
        GameBoardAppearanceDto appearance(Guid playerId) => preferences.TryGetValue(playerId, out var preference)
            ? new GameBoardAppearanceDto(preference.BoardThemeId, preference.BoardBorderThemeId, preference.PieceCollectionId, preference.PieceVariantId, preference.PieceSize, preference.BoardCoordinates.ToString())
            : new GameBoardAppearanceDto(null, null, null, null, 1m, "Outer");
        return new GameDto(game.Id, game.WhitePlayerId, game.BlackPlayerId, participant(game.WhitePlayerId), participant(game.BlackPlayerId), appearance(game.WhitePlayerId), appearance(game.BlackPlayerId), game.Variant, game.TimeControl, string.IsNullOrWhiteSpace(game.Origin) ? "Direct" : game.Origin, game.IsRated, tournament?.Id, tournament?.Name, game.Status.ToString(), game.InitialFen, game.CurrentFen, game.Pgn, game.ExpectedPly, game.ExpectedPly % 2 == 0 ? "White" : "Black", game.Moves.OrderByDescending(item => item.Ply).Select(item => (DateTimeOffset?)item.CreatedAtUtc).FirstOrDefault(), game.Revision, game.Result, game.TerminationReason, game.DrawOfferByPlayerId, game.DrawOfferCreatedAtUtc, game.WhiteTimeMs, game.BlackTimeMs, game.ClockStartedAtUtc, game.IsClockPaused, game.ClockPausedAtUtc, game.CreatedAtUtc, game.StartedAtUtc, game.FinishedAtUtc, game.Moves.OrderBy(item => item.Ply).Select(item => new GameMoveDto(item.Ply, item.PlayerId, item.From, item.To, item.Promotion, item.San, item.FenAfter, item.CreatedAtUtc)).ToArray());
    }
}
