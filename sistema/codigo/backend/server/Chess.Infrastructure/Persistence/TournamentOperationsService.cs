using System.Data;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class TournamentOperationsService(ChessDbContext db, IClock clock) : ITournamentOperationsService
{
    private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private const int SpectatorDelaySeconds = 15;
    private static readonly TimeSpan LobbyFreshness = TimeSpan.FromSeconds(30);

    public Task<TournamentRoundDto> StartAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => StartCoreAsync(tournamentId, actorUserId, cancellationToken), cancellationToken);

    public async Task CancelAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        await RetrySqlDeadlockAsync(() => CancelCoreAsync(tournamentId, actorUserId, cancellationToken), cancellationToken);
    }

    private async Task<bool> CancelCoreAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        _ = actorUserId;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, cancellationToken)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        if (await db.TournamentRounds.AsNoTracking().AnyAsync(item => item.TournamentId == tournamentId, cancellationToken))
            throw new DomainException("tournament.cannot_cancel", "A tournament with generated rounds cannot be cancelled.");
        tournament.Cancel();
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private async Task<TournamentRoundDto> StartCoreAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        _ = actorUserId;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, cancellationToken)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        var current = await db.TournamentRounds.Where(item => item.TournamentId == tournamentId).OrderByDescending(item => item.Number).FirstOrDefaultAsync(cancellationToken);
        if (current is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return await MapRoundAsync(current, cancellationToken);
        }
        EnsureSwissRounds(tournament);
        EnsureStartWindow(tournament, clock.UtcNow);
        var participants = await ActiveParticipantsAsync(tournamentId, cancellationToken);
        var registered = await db.TournamentParticipants.CountAsync(item => item.TournamentId == tournamentId, cancellationToken);
        if (registered < tournament.MinimumPlayers || participants.Count < 2)
            throw new DomainException("tournament.not_enough_players", "The tournament requires the configured registration minimum and at least two active participants.");
        tournament.Start();
        var round = await CreateRoundAsync(tournament, participants, 1, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await MapRoundAsync(round, cancellationToken);
    }

    public Task<TournamentRoundDto> GenerateNextRoundAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => GenerateNextRoundCoreAsync(tournamentId, actorUserId, cancellationToken), cancellationToken);

    public async Task<TournamentPairingCommandDto> PairAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var current = await db.TournamentRounds.AsNoTracking()
            .Where(item => item.TournamentId == tournamentId)
            .OrderByDescending(item => item.Number)
            .FirstOrDefaultAsync(cancellationToken);
        if (current is { Status: TournamentRoundStatus.Active })
            return new TournamentPairingCommandDto(await MapRoundAsync(current, cancellationToken), "RondaActivaRecuperada", false);
        var round = current is null
            ? await StartAsync(tournamentId, actorUserId, cancellationToken)
            : await GenerateNextRoundAsync(tournamentId, actorUserId, cancellationToken);
        return new TournamentPairingCommandDto(round, current is null ? "TorneoIniciado" : "SiguienteRondaGenerada", true);
    }

    private async Task<TournamentRoundDto> GenerateNextRoundCoreAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken)
    {
        _ = actorUserId;
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken) : null;
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, cancellationToken)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        if (tournament.Status != TournamentStatus.Running) throw new DomainException("tournament.not_running", "Only a running tournament can generate another round.");
        EnsureSwissRounds(tournament);
        var previous = await db.TournamentRounds.Where(item => item.TournamentId == tournamentId).OrderByDescending(item => item.Number).FirstOrDefaultAsync(cancellationToken)
            ?? throw new DomainException("tournament.round_not_found", "The tournament has no previous round.");
        // The previous completed round may already have produced the next active round when
        // the client lost its response. Returning that durable round makes the generation
        // command recoverable without opening a second round.
        if (previous.Status == TournamentRoundStatus.Active)
        {
            if (transaction is not null) await transaction.CommitAsync(cancellationToken);
            return await MapRoundAsync(previous, cancellationToken);
        }
        if (previous.Status != TournamentRoundStatus.Completed) throw new DomainException("tournament.round_not_complete", "The current round must finish before generating the next one.");
        if (previous.Number >= tournament.Rounds) throw new DomainException("tournament.round_limit_reached", "The tournament already reached its configured round limit.");
        var participants = await ActiveParticipantsAsync(tournamentId, cancellationToken);
        var round = await CreateRoundAsync(tournament, participants, previous.Number + 1, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await MapRoundAsync(round, cancellationToken);
    }

    public async Task<TournamentRoundDto?> GetCurrentRoundAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequirePublicTournamentAsync(tournamentId, cancellationToken);
        return await GetCurrentRoundCoreAsync(tournamentId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<TournamentRoundDto>> GetRoundsAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequirePublicTournamentAsync(tournamentId, cancellationToken);
        var rounds = await db.TournamentRounds.AsNoTracking()
            .Where(item => item.TournamentId == tournamentId)
            .OrderBy(item => item.Number)
            .ToArrayAsync(cancellationToken);
        var result = new List<TournamentRoundDto>(rounds.Length);
        foreach (var round in rounds) result.Add(await MapRoundAsync(round, cancellationToken));
        return result;
    }

    public async Task<IReadOnlyCollection<TournamentStandingDto>> GetStandingsAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequirePublicTournamentAsync(tournamentId, cancellationToken);
        return await GetStandingsCoreAsync(tournamentId, cancellationToken);
    }

    public async Task<TournamentLiveStateDto> GetLiveStateAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequirePublicTournamentAsync(tournamentId, cancellationToken);
        return await GetLiveStateCoreAsync(tournamentId, cancellationToken);
    }

    public async Task<TournamentRoundDto?> GetCurrentRoundForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequireTournamentAsync(tournamentId, cancellationToken);
        return await GetCurrentRoundCoreAsync(tournamentId, cancellationToken);
    }

    public async Task<IReadOnlyCollection<TournamentStandingDto>> GetStandingsForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequireTournamentAsync(tournamentId, cancellationToken);
        return await GetStandingsCoreAsync(tournamentId, cancellationToken);
    }

    public async Task<TournamentLiveStateDto> GetLiveStateForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequireTournamentAsync(tournamentId, cancellationToken);
        return await GetLiveStateCoreAsync(tournamentId, cancellationToken);
    }

    public Task<TournamentLiveStateDto> HeartbeatLobbyAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken) =>
        RetrySqlDeadlockAsync(() => HeartbeatLobbyCoreAsync(tournamentId, userId, cancellationToken), cancellationToken);

    private async Task<TournamentLiveStateDto> HeartbeatLobbyCoreAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken)
    {
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
            : null;
        var tournament = await db.Tournaments.SingleOrDefaultAsync(item => item.Id == tournamentId, cancellationToken)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        EnsureSwissRounds(tournament);
        if (tournament.Status != TournamentStatus.Running)
            throw new DomainException("tournament.not_running", "Only a running tournament accepts lobby presence.");
        var participant = await db.TournamentParticipants.SingleOrDefaultAsync(
            item => item.TournamentId == tournamentId && item.UserId == userId && item.Status == PublicationStatus.Active,
            cancellationToken)
            ?? throw new DomainException("tournament.registration_not_found", "The active tournament registration was not found.");
        participant.EnterTournamentLobby(clock.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null) await transaction.CommitAsync(cancellationToken);
        return await GetLiveStateCoreAsync(tournamentId, cancellationToken);
    }

    public async Task LeaveLobbyAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken)
    {
        var participant = await db.TournamentParticipants.SingleOrDefaultAsync(
            item => item.TournamentId == tournamentId && item.UserId == userId && item.Status == PublicationStatus.Active,
            cancellationToken);
        if (participant is null || !participant.IsInArenaLobby) return;
        participant.LeaveTournamentLobby();
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<TournamentLiveStateDto> GetLiveStateCoreAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        var tournament = await db.Tournaments.AsNoTracking().SingleAsync(item => item.Id == tournamentId, cancellationToken);
        var participantRows = await (from participant in db.TournamentParticipants.AsNoTracking()
                                     join user in db.Users.AsNoTracking() on participant.UserId equals user.Id
                                     where participant.TournamentId == tournamentId
                                     select new
                                     {
                                         participant.UserId,
                                         user.DisplayName,
                                         user.PublicAvatarUrl,
                                         participant.Status,
                                         participant.Rank,
                                         participant.Score,
                                         participant.Wins,
                                         participant.Draws,
                                         participant.Losses,
                                         participant.Streak,
                                         participant.IsInArenaLobby,
                                         participant.ArenaLobbyHeartbeatAtUtc,
                                         participant.ActiveArenaGameId
                                     }).ToArrayAsync(cancellationToken);

        var userIds = participantRows.Select(item => item.UserId).ToArray();
        var ratingTypeCode = RatingContextPolicy.FromSeconds(tournament.InitialSeconds, tournament.IncrementSeconds);
        var contextualRatings = await db.PlayerRatingContexts.AsNoTracking()
            .Where(item => userIds.Contains(item.UserId) && item.TypeCode == ratingTypeCode)
            .ToDictionaryAsync(item => item.UserId, item => item.Rating, cancellationToken);
        var baseRatings = await db.PlayerRatings.AsNoTracking()
            .Where(item => userIds.Contains(item.UserId))
            .ToDictionaryAsync(item => item.UserId, item => item.Rating, cancellationToken);
        int RatingFor(Guid userId) => contextualRatings.GetValueOrDefault(userId, baseRatings.GetValueOrDefault(userId, PlayerRating.InitialRating));

        var gameRows = await (from pairing in db.TournamentPairings.AsNoTracking()
                              join round in db.TournamentRounds.AsNoTracking() on pairing.TournamentRoundId equals round.Id
                              join game in db.Games.AsNoTracking() on pairing.GameId equals game.Id
                              where pairing.TournamentId == tournamentId
                              select new { pairing, RoundNumber = round.Number, game }).ToArrayAsync(cancellationToken);
        var freshAfter = clock.UtcNow - LobbyFreshness;
        var freshLobbyUsers = participantRows
            .Where(item => item.Status == PublicationStatus.Active && item.IsInArenaLobby && item.ArenaLobbyHeartbeatAtUtc >= freshAfter)
            .Select(item => item.UserId)
            .ToHashSet();
        var readyGameIds = gameRows
            .Where(item => item.game.Status == GameStatus.Active && item.pairing.BlackUserId is Guid blackUserId &&
                (!item.game.IsClockPaused || freshLobbyUsers.Contains(item.pairing.WhiteUserId) && freshLobbyUsers.Contains(blackUserId)))
            .Select(item => item.game.Id)
            .ToHashSet();
        var activeGameByUser = gameRows
            .Where(item => readyGameIds.Contains(item.game.Id))
            .SelectMany(item => new[]
            {
                new { item.pairing.WhiteUserId, GameId = item.game.Id },
                new { WhiteUserId = item.pairing.BlackUserId ?? Guid.Empty, GameId = item.game.Id }
            })
            .Where(item => item.WhiteUserId != Guid.Empty)
            .GroupBy(item => item.WhiteUserId)
            .ToDictionary(group => group.Key, group => group.OrderBy(item => item.GameId).First().GameId);
        var names = participantRows.ToDictionary(item => item.UserId, item => item.DisplayName);
        var liveGames = gameRows
            .Where(item => readyGameIds.Contains(item.game.Id) && item.pairing.BlackUserId is not null)
            .OrderBy(item => item.RoundNumber)
            .ThenBy(item => item.pairing.CreatedAtUtc)
            .Select(item => new TournamentLiveGameDto(
                item.game.Id,
                item.RoundNumber,
                item.pairing.WhiteUserId,
                names.GetValueOrDefault(item.pairing.WhiteUserId, "Blancas"),
                RatingFor(item.pairing.WhiteUserId),
                item.pairing.BlackUserId!.Value,
                names.GetValueOrDefault(item.pairing.BlackUserId.Value, "Negras"),
                RatingFor(item.pairing.BlackUserId.Value),
                item.game.Status.ToString(),
                item.game.ExpectedPly,
                item.game.Revision,
                item.game.WhiteTimeMs,
                item.game.BlackTimeMs,
                item.game.StartedAtUtc,
                $"/torneos/{tournamentId}/partidas/{item.game.Id}"))
            .ToArray();
        var players = participantRows
            .OrderBy(item => item.Status == PublicationStatus.Active ? 0 : 1)
            .ThenBy(item => item.Rank <= 0 ? int.MaxValue : item.Rank)
            .ThenByDescending(item => item.Score)
            .ThenBy(item => item.DisplayName)
            .Select(item =>
            {
                Guid? activeGameId = item.ActiveArenaGameId;
                if (activeGameId is null && activeGameByUser.TryGetValue(item.UserId, out var swissGameId)) activeGameId = swissGameId;
                var isFreshInLobby = freshLobbyUsers.Contains(item.UserId);
                var liveStatus = item.Status != PublicationStatus.Active ? "Withdrawn"
                    : activeGameId is not null ? "Playing"
                    : isFreshInLobby ? "Lobby"
                    : "Registered";
                return new TournamentLivePlayerDto(
                    item.UserId, item.DisplayName, item.PublicAvatarUrl, liveStatus, item.Rank, item.Score,
                    item.Wins, item.Draws, item.Losses, item.Streak, RatingFor(item.UserId),
                    isFreshInLobby, item.ArenaLobbyHeartbeatAtUtc, activeGameId);
            })
            .ToArray();
        var tournamentGameIds = gameRows.Select(item => item.game.Id).ToArray();
        var totalMoves = tournamentGameIds.Length == 0
            ? 0
            : await db.GameMoves.AsNoTracking().CountAsync(item => tournamentGameIds.Contains(item.GameId), cancellationToken);

        return new TournamentLiveStateDto(
            tournamentId,
            tournament.Status.ToString(),
            clock.UtcNow,
            players.Length,
            players.Count(item => item.Status != "Withdrawn"),
            freshLobbyUsers.Count,
            liveGames.Length,
            gameRows.Count(item => item.game.Status == GameStatus.Finished),
            totalMoves,
            players,
            liveGames);
    }

    public async Task<IReadOnlyCollection<TournamentParticipantAdministrationDto>> GetParticipantsForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequireTournamentAsync(tournamentId, cancellationToken);
        var tournament = await db.Tournaments.AsNoTracking().SingleAsync(item => item.Id == tournamentId, cancellationToken);
        var rows = await (from participant in db.TournamentParticipants.AsNoTracking()
                          join user in db.Users.AsNoTracking() on participant.UserId equals user.Id
                          where participant.TournamentId == tournamentId
                          select new
                          {
                              participant.UserId,
                              user.DisplayName,
                              user.PublicAvatarUrl,
                              participant.Status,
                              participant.Rank,
                              participant.Score,
                              participant.Wins,
                              participant.Draws,
                              participant.Losses,
                              participant.Streak,
                              participant.IsInArenaLobby,
                              participant.ActiveArenaGameId
                          })
            .ToListAsync(cancellationToken);
        var ratings = await GetTournamentRatingsAsync(tournament, rows.Select(item => item.UserId), cancellationToken);

        return rows
            .OrderBy(item => item.Status == PublicationStatus.Active ? 0 : 1)
            .ThenBy(item => item.Rank <= 0 ? int.MaxValue : item.Rank)
            .ThenByDescending(item => item.Score)
            .ThenBy(item => item.DisplayName)
            .Select(item => new TournamentParticipantAdministrationDto(
                item.UserId, item.DisplayName, item.PublicAvatarUrl, item.Status.ToString(), item.Rank, item.Score,
                item.Wins, item.Draws, item.Losses, item.Streak, ratings.GetValueOrDefault(item.UserId, PlayerRating.InitialRating),
                item.IsInArenaLobby, item.ActiveArenaGameId is not null))
            .ToArray();
    }

    public async Task<TournamentAdministrationOverviewDto> GetAdministrationOverviewAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        var tournament = await db.Tournaments.AsNoTracking().SingleOrDefaultAsync(item => item.Id == tournamentId, cancellationToken)
            ?? throw new DomainException("tournament.not_found", "The tournament was not found.");
        var participants = await db.TournamentParticipants.AsNoTracking().Where(item => item.TournamentId == tournamentId).ToArrayAsync(cancellationToken);
        var rounds = await db.TournamentRounds.AsNoTracking().Where(item => item.TournamentId == tournamentId).OrderBy(item => item.Number).ToArrayAsync(cancellationToken);
        var pairings = await db.TournamentPairings.AsNoTracking().Where(item => item.TournamentId == tournamentId).ToArrayAsync(cancellationToken);
        var roundDtos = new List<TournamentRoundDto>(rounds.Length);
        foreach (var round in rounds) roundDtos.Add(await MapRoundAsync(round, cancellationToken));
        var active = participants.Count(item => item.Status == PublicationStatus.Active);
        var current = rounds.LastOrDefault();
        var isSwiss = string.Equals(tournament.Type, "Swiss", StringComparison.OrdinalIgnoreCase);
        var now = clock.UtcNow;
        var isWithinStartWindow = now >= tournament.StartsAtUtc && now < tournament.EndsAtUtc;
        var canStart = tournament.Status == TournamentStatus.Scheduled && isWithinStartWindow && participants.Length >= tournament.MinimumPlayers && active >= 2 && isSwiss;
        var canNext = tournament.Status == TournamentStatus.Running && isSwiss && current is { Status: TournamentRoundStatus.Completed } && current.Number < tournament.Rounds;
        var blocking = canStart || canNext ? null
            : tournament.Status == TournamentStatus.Scheduled && now < tournament.StartsAtUtc ? $"El torneo iniciará automáticamente el {tournament.StartsAtUtc:O}."
            : tournament.Status == TournamentStatus.Scheduled && now >= tournament.EndsAtUtc ? "El horario programado del torneo ya finalizó."
            : tournament.Status == TournamentStatus.Scheduled && participants.Length < tournament.MinimumPlayers ? $"Faltan {tournament.MinimumPlayers - participants.Length} inscripción(es) para alcanzar el mínimo configurado."
            : tournament.Status == TournamentStatus.Scheduled && active < 2 ? "Se requieren al menos dos participantes activos para iniciar."
            : !isSwiss ? "Arena se opera desde su flujo continuo, no mediante rondas suizas."
            : current is { Status: TournamentRoundStatus.Active } ? "La ronda activa debe completarse antes de generar la siguiente."
            : tournament.Status.ToString();
        return new TournamentAdministrationOverviewDto(tournament.Id, tournament.Code, tournament.Name, tournament.Type, tournament.Status.ToString(), tournament.Visibility, tournament.StartsAtUtc, tournament.EndsAtUtc, tournament.MinimumPlayers, participants.Length, active, tournament.Rounds, rounds.Count(round => round.Status == TournamentRoundStatus.Completed), pairings.Length, pairings.Count(pairing => pairing.IsCompleted), canStart, canNext, blocking, roundDtos);
    }

    private async Task<TournamentRoundDto?> GetCurrentRoundCoreAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        var round = await db.TournamentRounds.AsNoTracking().Where(item => item.TournamentId == tournamentId).OrderByDescending(item => item.Number).FirstOrDefaultAsync(cancellationToken);
        return round is null ? null : await MapRoundAsync(round, cancellationToken);
    }

    private async Task<IReadOnlyCollection<TournamentStandingDto>> GetStandingsCoreAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        await RequireTournamentAsync(tournamentId, cancellationToken);
        var tournament = await db.Tournaments.AsNoTracking().SingleAsync(item => item.Id == tournamentId, cancellationToken);
        var rows = await (from participant in db.TournamentParticipants.AsNoTracking()
                          join user in db.Users.AsNoTracking() on participant.UserId equals user.Id
                          where participant.TournamentId == tournamentId && participant.Status == PublicationStatus.Active
                          select new { participant, user.DisplayName })
            .ToListAsync(cancellationToken);
        var ratings = await GetTournamentRatingsAsync(tournament, rows.Select(item => item.participant.UserId), cancellationToken);
        var scores = rows.ToDictionary(item => item.participant.UserId, item => item.participant.Score);
        var pairings = await db.TournamentPairings.AsNoTracking().Where(item => item.TournamentId == tournamentId && item.BlackUserId != null).ToArrayAsync(cancellationToken);
        var ranked = rows.Select(item => new
            {
                Item = item,
                Buchholz = pairings.Where(pairing => pairing.WhiteUserId == item.participant.UserId || pairing.BlackUserId == item.participant.UserId)
                    .Sum(pairing => scores.GetValueOrDefault(pairing.WhiteUserId == item.participant.UserId ? pairing.BlackUserId!.Value : pairing.WhiteUserId))
            })
            .OrderByDescending(item => item.Item.participant.Score).ThenByDescending(item => item.Buchholz).ThenByDescending(item => item.Item.participant.Wins).ThenByDescending(item => ratings.GetValueOrDefault(item.Item.participant.UserId, PlayerRating.InitialRating)).ThenBy(item => item.Item.DisplayName)
            .ToArray();
        return ranked.Select((item, index) => new TournamentStandingDto(index + 1, item.Item.participant.UserId, item.Item.DisplayName, item.Item.participant.Score, item.Buchholz, item.Item.participant.Wins, item.Item.participant.Draws, item.Item.participant.Losses, ratings.GetValueOrDefault(item.Item.participant.UserId, PlayerRating.InitialRating))).ToArray();
    }

    private async Task<Dictionary<Guid, int>> GetTournamentRatingsAsync(Tournament tournament, IEnumerable<Guid> userIds, CancellationToken cancellationToken)
    {
        var ids = userIds.Distinct().ToArray();
        var baseRatings = await db.PlayerRatings.AsNoTracking()
            .Where(item => ids.Contains(item.UserId))
            .ToDictionaryAsync(item => item.UserId, item => item.Rating, cancellationToken);
        var typeCode = RatingContextPolicy.FromSeconds(tournament.InitialSeconds, tournament.IncrementSeconds);
        var contextual = await db.PlayerRatingContexts.AsNoTracking()
            .Where(item => ids.Contains(item.UserId) && item.TypeCode == typeCode)
            .ToDictionaryAsync(item => item.UserId, item => item.Rating, cancellationToken);
        return ids.ToDictionary(id => id, id => contextual.GetValueOrDefault(id, baseRatings.GetValueOrDefault(id, PlayerRating.InitialRating)));
    }

    public async Task<TournamentSpectatorGameDto?> GetSpectatorGameAsync(Guid tournamentId, Guid gameId, CancellationToken cancellationToken)
    {
        await RequirePublicTournamentAsync(tournamentId, cancellationToken);
        return await GetSpectatorGameCoreAsync(tournamentId, gameId, cancellationToken);
    }

    public async Task<TournamentSpectatorGameDto?> GetSpectatorGameForAdministrationAsync(Guid tournamentId, Guid gameId, CancellationToken cancellationToken)
    {
        await RequireTournamentAsync(tournamentId, cancellationToken);
        return await GetSpectatorGameCoreAsync(tournamentId, gameId, cancellationToken);
    }

    private async Task<TournamentSpectatorGameDto?> GetSpectatorGameCoreAsync(Guid tournamentId, Guid gameId, CancellationToken cancellationToken)
    {
        var pairing = await db.TournamentPairings.AsNoTracking().SingleOrDefaultAsync(item => item.TournamentId == tournamentId && item.GameId == gameId, cancellationToken);
        if (pairing is null) return null;
        var game = await db.Games.AsNoTracking().Include(item => item.Moves).SingleOrDefaultAsync(item => item.Id == gameId, cancellationToken);
        if (game is null) return null;
        var players = await db.Users.AsNoTracking().Where(item => item.Id == pairing.WhiteUserId || item.Id == pairing.BlackUserId).ToDictionaryAsync(item => item.Id, item => item.DisplayName, cancellationToken);
        var allMoves = game.Moves.OrderBy(move => move.Ply).ToArray();
        var delayApplies = game.Status == GameStatus.Active;
        var visibleBefore = clock.UtcNow.AddSeconds(-SpectatorDelaySeconds);
        var visibleMoves = delayApplies ? allMoves.Where(move => move.CreatedAtUtc <= visibleBefore).ToArray() : allMoves;
        var nextHiddenMove = delayApplies ? allMoves.FirstOrDefault(move => move.CreatedAtUtc > visibleBefore) : null;
        var visibleFen = visibleMoves.LastOrDefault()?.FenAfter ?? game.InitialFen;
        var visiblePgn = string.Join(' ', visibleMoves.Select(move => move.Ply % 2 == 1 ? $"{(move.Ply + 1) / 2}. {move.San}" : move.San));
        return new TournamentSpectatorGameDto(game.Id, players.GetValueOrDefault(pairing.WhiteUserId, "Blancas"), pairing.BlackUserId is Guid black ? players.GetValueOrDefault(black, "Negras") : "Negras", game.Variant, game.TimeControl, game.Status.ToString(), game.InitialFen, visibleFen, visiblePgn, visibleMoves.Length, game.Revision, game.Result, game.WhiteTimeMs, game.BlackTimeMs, visibleMoves.Select(move => new TournamentSpectatorMoveDto(move.Ply, move.San, move.FenAfter, move.CreatedAtUtc)).ToArray(), delayApplies ? SpectatorDelaySeconds : 0, nextHiddenMove?.CreatedAtUtc.AddSeconds(SpectatorDelaySeconds));
    }

    public async Task SettleCompletedGameAsync(Game game, CancellationToken cancellationToken)
    {
        if (game.Status != GameStatus.Finished || string.IsNullOrWhiteSpace(game.Result)) return;
        if (!db.Database.IsSqlServer())
        {
            _ = await SettleCompletedGameCoreAsync(game, cancellationToken);
            return;
        }

        var tournamentId = await db.TournamentPairings.AsNoTracking()
            .Where(item => item.GameId == game.Id)
            .Select(item => (Guid?)item.TournamentId)
            .SingleOrDefaultAsync(cancellationToken);
        if (tournamentId is null) return;

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        var resource = $"ChessAI:TournamentSettlement:{tournamentId.Value:N}";
        await db.Database.ExecuteSqlInterpolatedAsync($"DECLARE @lockResult int; EXEC @lockResult = sp_getapplock @Resource={resource}, @LockMode=N'Exclusive', @LockOwner=N'Transaction', @LockTimeout=15000; IF @lockResult < 0 THROW 51000, 'The tournament settlement lock could not be acquired.', 1;", cancellationToken);
        if (!await SettleCompletedGameCoreAsync(game, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return;
        }
        var reservations = await db.ActiveGameParticipants.Where(item => item.GameId == game.Id).ToArrayAsync(cancellationToken);
        db.ActiveGameParticipants.RemoveRange(reservations.Where(item => item.GameId == game.Id));
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<bool> SettleCompletedGameCoreAsync(Game game, CancellationToken cancellationToken)
    {
        var pairing = await db.TournamentPairings.SingleOrDefaultAsync(item => item.GameId == game.Id, cancellationToken);
        if (pairing is null || !pairing.Settle(game.Result!, clock.UtcNow)) return false;
        var tournament = await db.Tournaments.SingleAsync(item => item.Id == pairing.TournamentId, cancellationToken);
        var isArena = string.Equals(tournament.Type, "Arena", StringComparison.OrdinalIgnoreCase);
        var finishedWithinTournament = game.FinishedAtUtc is DateTimeOffset finishedAtUtc && finishedAtUtc <= tournament.EndsAtUtc;
        var participants = await db.TournamentParticipants.Where(item => item.TournamentId == pairing.TournamentId && (item.UserId == pairing.WhiteUserId || item.UserId == pairing.BlackUserId)).ToDictionaryAsync(item => item.UserId, cancellationToken);
        if (isArena)
        {
            if (finishedWithinTournament)
            {
                participants[pairing.WhiteUserId].RecordArenaResult(pairing.WhiteScore, tournament.MinimumStreak, tournament.StreakIncrement, tournament.MaximumStreak);
                if (pairing.BlackUserId is Guid arenaOpponentId) participants[arenaOpponentId].RecordArenaResult(pairing.BlackScore, tournament.MinimumStreak, tournament.StreakIncrement, tournament.MaximumStreak);
            }
            participants[pairing.WhiteUserId].CompleteArenaGame(game.Id);
            if (pairing.BlackUserId is Guid arenaBlackUserId) participants[arenaBlackUserId].CompleteArenaGame(game.Id);
        }
        else if (finishedWithinTournament)
        {
            participants[pairing.WhiteUserId].RecordScore(pairing.WhiteScore);
            if (pairing.BlackUserId is Guid blackUserId) participants[blackUserId].RecordScore(pairing.BlackScore);
        }
        var round = await db.TournamentRounds.SingleAsync(item => item.Id == pairing.TournamentRoundId, cancellationToken);
        var roundPairings = await db.TournamentPairings.Where(item => item.TournamentRoundId == round.Id).ToArrayAsync(cancellationToken);
        var complete = roundPairings.All(item => item.CompletedAtUtc is not null);
        if (!complete) return true;
        round.Complete(clock.UtcNow);
        if (isArena) return true;
        if (!finishedWithinTournament || round.Number >= tournament.Rounds)
        {
            tournament.Finish();
            return true;
        }

        var activeParticipants = await ActiveParticipantsAsync(tournament.Id, cancellationToken);
        if (activeParticipants.Count < 2)
        {
            tournament.Finish();
            return true;
        }
        await CreateRoundAsync(tournament, activeParticipants, round.Number + 1, cancellationToken);
        return true;
    }

    private async Task<TournamentRound> CreateRoundAsync(Tournament tournament, IReadOnlyCollection<TournamentParticipant> participants, int number, CancellationToken cancellationToken)
    {
        if (tournament.InitialSeconds < 60)
            throw new DomainException("tournament.unsupported_game_configuration", "Tournament rounds require at least sixty initial seconds.");
        var variant = GameVariants.NormalizeSupported(tournament.Variant);
        var now = clock.UtcNow;
        var round = TournamentRound.Create(tournament.Id, number, now);
        db.TournamentRounds.Add(round);
        var participantIds = participants.Select(participant => participant.UserId).ToArray();
        var activeReservations = await db.ActiveGameParticipants
            .Where(item => participantIds.Contains(item.UserId))
            .ToDictionaryAsync(item => item.UserId, cancellationToken);
        var persistedTournamentGameIds = await db.TournamentPairings.AsNoTracking()
            .Where(item => item.TournamentId == tournament.Id && item.GameId != null)
            .Select(item => item.GameId!.Value)
            .ToArrayAsync(cancellationToken);
        var tournamentGameIds = persistedTournamentGameIds
            .Concat(db.ChangeTracker.Entries<TournamentPairing>()
                .Where(entry => entry.Entity.TournamentId == tournament.Id && entry.Entity.GameId != null)
                .Select(entry => entry.Entity.GameId!.Value))
            .ToHashSet();
        var baseRatings = await db.PlayerRatings.AsNoTracking().Where(item => participantIds.Contains(item.UserId)).ToDictionaryAsync(item => item.UserId, item => item.Rating, cancellationToken);
        var ratingTypeCode = RatingContextPolicy.FromSeconds(tournament.InitialSeconds, tournament.IncrementSeconds);
        var contextualRatings = await db.PlayerRatingContexts.AsNoTracking()
            .Where(item => participantIds.Contains(item.UserId) && item.TypeCode == ratingTypeCode)
            .ToDictionaryAsync(item => item.UserId, item => item.Rating, cancellationToken);
        var lastRatingVariations = (await db.RatingChanges.AsNoTracking()
                .Where(item => participantIds.Contains(item.UserId) && item.RatingContext == $"standard:{ratingTypeCode}")
                .OrderByDescending(item => item.CreatedAtUtc)
                .ToArrayAsync(cancellationToken))
            .GroupBy(item => item.UserId)
            .ToDictionary(group => group.Key, group => group.First().Delta);
        var persistedPairings = await db.TournamentPairings.AsNoTracking()
            .Where(item => item.TournamentId == tournament.Id)
            .OrderBy(item => item.CreatedAtUtc)
            .ToArrayAsync(cancellationToken);
        var trackedPairings = db.ChangeTracker.Entries<TournamentPairing>()
            .Where(entry => entry.Entity.TournamentId == tournament.Id)
            .Select(entry => entry.Entity)
            .ToDictionary(item => item.Id);
        var allPairings = persistedPairings
            .Select(item => trackedPairings.GetValueOrDefault(item.Id, item))
            .Concat(trackedPairings.Values.Where(item => persistedPairings.All(persisted => persisted.Id != item.Id)))
            .OrderBy(item => item.CreatedAtUtc)
            .ToArray();
        var pairingHistory = allPairings.Select(item => new TournamentPairingHistory(item.WhiteUserId, item.BlackUserId, item.CreatedAtUtc)).ToArray();
        DateTimeOffset? LastPointAt(Guid userId) => allPairings
            .Where(item => item.CompletedAtUtc is not null &&
                (item.WhiteUserId == userId && item.WhiteScore > 0m || item.BlackUserId == userId && item.BlackScore > 0m))
            .Select(item => item.CompletedAtUtc)
            .OrderByDescending(item => item)
            .FirstOrDefault();
        var plans = TournamentPairingPlanner.Create(
            participants.Select(item => new TournamentPairingSeed(
                item.UserId,
                item.Score,
                contextualRatings.GetValueOrDefault(item.UserId, baseRatings.GetValueOrDefault(item.UserId, PlayerRating.InitialRating)),
                lastRatingVariations.GetValueOrDefault(item.UserId),
                LastPointAt(item.UserId),
                item.Id)),
            pairingHistory);
        foreach (var plan in plans)
        {
            if (plan.BlackUserId is not Guid blackUserId)
            {
                participants.Single(item => item.UserId == plan.WhiteUserId).RecordSwissBye();
                db.TournamentPairings.Add(TournamentPairing.CreateBye(tournament.Id, round.Id, plan.WhiteUserId, now));
                continue;
            }
            var game = Game.Create(plan.WhiteUserId, blackUserId, variant, $"{Math.Max(1, (int)Math.Ceiling(tournament.InitialSeconds / 60d))}+{tournament.IncrementSeconds}", tournament.InitialSeconds * 1000L, tournament.InitialFen ?? InitialFen, now, origin: "Tournament", isRated: GameVariants.IsCompetitive(variant));
            game.PauseClock(now);
            db.Games.Add(game);
            ReserveTournamentPlayer(plan.WhiteUserId, game.Id);
            ReserveTournamentPlayer(blackUserId, game.Id);
            db.TournamentPairings.Add(TournamentPairing.Create(tournament.Id, round.Id, plan.WhiteUserId, blackUserId, game.Id, now));
        }
        return round;

        void ReserveTournamentPlayer(Guid userId, Guid gameId)
        {
            if (!activeReservations.TryGetValue(userId, out var reservation))
            {
                reservation = ActiveGameParticipant.Create(gameId, userId, now);
                activeReservations[userId] = reservation;
                db.ActiveGameParticipants.Add(reservation);
                return;
            }
            if (!tournamentGameIds.Contains(reservation.GameId))
                throw new DomainException("tournament.participant_busy", "A tournament participant already has another active game.");
            reservation.ReassignToGame(gameId, now);
        }
    }

    private static void EnsureSwissRounds(Tournament tournament)
    {
        if (!string.Equals(tournament.Type, "Swiss", StringComparison.OrdinalIgnoreCase))
            throw new DomainException("tournament.unsupported_type", "Arena tournaments require their dedicated continuous pairing workflow.");
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> operation, CancellationToken cancellationToken)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (Exception exception) when (db.Database.IsSqlServer() && attempt < maximumAttempts && IsSqlDeadlock(exception))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), cancellationToken);
            }
        }
    }

    private static bool IsSqlDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 }) return true;
        }
        return false;
    }

    private async Task<IReadOnlyCollection<TournamentParticipant>> ActiveParticipantsAsync(Guid tournamentId, CancellationToken cancellationToken) =>
        await db.TournamentParticipants.Where(item => item.TournamentId == tournamentId && item.Status == PublicationStatus.Active).ToArrayAsync(cancellationToken);

    private static void EnsureStartWindow(Tournament tournament, DateTimeOffset now)
    {
        if (now < tournament.StartsAtUtc)
            throw new DomainException("tournament.start_not_due", "The tournament cannot start before its scheduled time.");
        if (now >= tournament.EndsAtUtc)
            throw new DomainException("tournament.schedule_closed", "The tournament schedule has already ended.");
    }

    private async Task RequirePublicTournamentAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        if (!await db.Tournaments.AsNoTracking().AnyAsync(item => item.Id == tournamentId && item.Visibility == "Public" && item.Status != TournamentStatus.Cancelled, cancellationToken))
            throw new DomainException("tournament.not_found", "The public tournament was not found.");
    }

    private async Task RequireTournamentAsync(Guid tournamentId, CancellationToken cancellationToken)
    {
        if (!await db.Tournaments.AsNoTracking().AnyAsync(item => item.Id == tournamentId, cancellationToken))
            throw new DomainException("tournament.not_found", "The tournament was not found.");
    }

    private async Task<TournamentRoundDto> MapRoundAsync(TournamentRound round, CancellationToken cancellationToken)
    {
        var pairings = await db.TournamentPairings.AsNoTracking().Where(item => item.TournamentRoundId == round.Id).OrderBy(item => item.CreatedAtUtc).ToArrayAsync(cancellationToken);
        var userIds = pairings.SelectMany(item => item.BlackUserId is Guid black ? new[] { item.WhiteUserId, black } : new[] { item.WhiteUserId }).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(item => userIds.Contains(item.Id)).ToDictionaryAsync(item => item.Id, item => item.DisplayName, cancellationToken);
        return new TournamentRoundDto(round.Id, round.Number, round.Status.ToString(), pairings.Select(item => new TournamentPairingDto(item.Id, item.WhiteUserId, names.GetValueOrDefault(item.WhiteUserId, "Jugador"), item.BlackUserId, item.BlackUserId is Guid black ? names.GetValueOrDefault(black, "Jugador") : null, item.GameId, item.Result, item.WhiteScore, item.BlackScore, item.IsCompleted)).ToArray());
    }
}
