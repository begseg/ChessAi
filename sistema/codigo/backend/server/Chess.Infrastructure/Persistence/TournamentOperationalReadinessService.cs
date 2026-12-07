using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class TournamentOperationalReadinessService(ChessDbContext db, IClock clock) : ITournamentOperationalReadinessService
{
    private static readonly TimeSpan ArenaLobbyFreshness = TimeSpan.FromSeconds(30);

    public async Task<TournamentOperationalReadinessDto> GetAsync(CancellationToken cancellationToken)
    {
        var observedAt = clock.UtcNow;
        var staleBefore = observedAt.Subtract(ArenaLobbyFreshness);
        var runningTournaments = await db.Tournaments.AsNoTracking()
            .CountAsync(item => item.Status == TournamentStatus.Running, cancellationToken);
        var activeTournamentGames = await (
            from pairing in db.TournamentPairings.AsNoTracking()
            join game in db.Games.AsNoTracking() on pairing.GameId equals game.Id
            where game.Status == GameStatus.Active
            select game.Id).Distinct().CountAsync(cancellationToken);
        var staleArenaLobbies = await db.TournamentParticipants.AsNoTracking()
            .CountAsync(item => item.IsInArenaLobby
                && item.ActiveArenaGameId == null
                && item.ArenaLobbyHeartbeatAtUtc != null
                && item.ArenaLobbyHeartbeatAtUtc < staleBefore, cancellationToken);
        var orphanedArenaGameReferences = await db.TournamentParticipants.AsNoTracking()
            .CountAsync(participant => participant.ActiveArenaGameId != null
                && !db.Games.Any(game => game.Id == participant.ActiveArenaGameId && game.Status == GameStatus.Active), cancellationToken);
        var runningSwissWithoutActiveRound = await db.Tournaments.AsNoTracking()
            .CountAsync(tournament => tournament.Status == TournamentStatus.Running
                && tournament.Type != "Arena"
                && !db.TournamentRounds.Any(round => round.TournamentId == tournament.Id && round.Status == TournamentRoundStatus.Active), cancellationToken);
        var activeRoundsWithoutOpenPairings = await db.TournamentRounds.AsNoTracking()
            .CountAsync(round => round.Status == TournamentRoundStatus.Active
                && db.TournamentPairings.Any(pairing => pairing.TournamentRoundId == round.Id)
                && !db.TournamentPairings.Any(pairing => pairing.TournamentRoundId == round.Id && pairing.CompletedAtUtc == null), cancellationToken);

        var alerts = new List<TournamentOperationalAlertDto>();
        AddAlert(alerts, "tournament.arena_lobby_stale", "warning", staleArenaLobbies, "Ejecutar el vencimiento idempotente de lobbies Arena y volver a consultar el diagnóstico.");
        AddAlert(alerts, "tournament.arena_game_reference_orphaned", "critical", orphanedArenaGameReferences, "Detener emparejamientos, revisar la partida referenciada y aplicar la reparación versionada del runbook.");
        AddAlert(alerts, "tournament.swiss_round_missing", "critical", runningSwissWithoutActiveRound, "Reintentar Pair de forma idempotente; si persiste, preservar evidencia y escalar antes de mutar datos.");
        AddAlert(alerts, "tournament.round_completion_pending", "warning", activeRoundsWithoutOpenPairings, "Reintentar la conciliación de ronda; no crear una ronda manual duplicada.");

        return new TournamentOperationalReadinessDto(
            observedAt,
            runningTournaments,
            activeTournamentGames,
            staleArenaLobbies,
            orphanedArenaGameReferences,
            runningSwissWithoutActiveRound,
            activeRoundsWithoutOpenPairings,
            alerts.Any(item => item.Severity == "critical") ? "Critical" : alerts.Count > 0 ? "Warning" : "Healthy",
            alerts);
    }

    private static void AddAlert(List<TournamentOperationalAlertDto> alerts, string code, string severity, int count, string recoveryAction)
    {
        if (count > 0) alerts.Add(new TournamentOperationalAlertDto(code, severity, count, recoveryAction));
    }
}
