using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Games;
using System.Globalization;

namespace Chess.Application.Games;

public sealed class GameService(
    IGameStore gameStore,
    IIdentityStore identityStore,
    IChessRulesEngine rulesEngine,
    IRatingService ratingService,
    ITournamentOperationsService tournamentOperations,
    IGameRealtimePublisher gameRealtime,
    IClock clock,
    IGameConfigurationPolicy? gameConfigurationPolicy = null)
{
    private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public async Task<GameDto> CreateAsync(
        Guid playerId,
        CreateGameRequest request,
        CancellationToken cancellationToken)
    {
        var player = await identityStore.FindUserByIdAsync(playerId, cancellationToken);
        if (request.CommandId is Guid commandId)
        {
            var replay = await gameStore.FindByCreationCommandAsync(playerId, commandId, cancellationToken);
            if (replay is not null) return await MapAsync(replay, cancellationToken);
        }
        var opponent = await identityStore.FindUserByIdAsync(request.OpponentId, cancellationToken);
        if (player is null || !player.IsActive)
        {
            throw new DomainException("identity.invalid_session", "The authenticated user is no longer active.");
        }

        if (opponent is null || !opponent.IsActive)
        {
            throw new DomainException("game.opponent_not_found", "The selected opponent is not available.");
        }

        if (await gameStore.HasActiveGameForUserAsync(playerId, cancellationToken) ||
            await gameStore.HasActiveGameForUserAsync(request.OpponentId, cancellationToken))
        {
            throw new DomainException("game.player_busy", "A player is already in an active game.");
        }

        var initialTimeMs = ParseInitialTime(request.TimeControl);
        var variant = GameVariants.NormalizeSupported(request.Variant);
        if (gameConfigurationPolicy is not null)
        {
            await gameConfigurationPolicy.EnsureActiveTimeControlAsync(request.TimeControl, cancellationToken);
            await gameConfigurationPolicy.EnsureActiveVariantAsync(variant, cancellationToken);
        }
        var requestedInitialFen = string.IsNullOrWhiteSpace(request.InitialFen) ? null : request.InitialFen.Trim();
        if (!GameVariants.AllowsCustomInitialFen(variant) && requestedInitialFen is not null)
            throw new DomainException("game.initial_fen_not_allowed", "Only Handicap games may define a custom initial FEN.");
        var initialFen = requestedInitialFen is null
            ? GameVariants.IsChess960(variant) ? Chess960.CreateInitialFen(Random.Shared.Next(960)) : InitialFen
            : requestedInitialFen;
        if (!rulesEngine.IsValidFen(initialFen))
            throw new DomainException("game.invalid_initial_fen", "The requested initial position is invalid.");
        if (GameVariants.IsChess960(variant) && !Chess960.IsInitialFen(initialFen))
            throw new DomainException("game.chess960_initial_fen_invalid", "Chess960 games require a valid Fischer Random starting position.");
        var isCustomInitialPosition = !string.Equals(initialFen, InitialFen, StringComparison.Ordinal);
        var game = Game.Create(playerId, request.OpponentId, variant, request.TimeControl, initialTimeMs, initialFen, clock.UtcNow, creationCommandId: request.CommandId, origin: "Direct", isRated: !isCustomInitialPosition);
        await gameStore.AddAsync(game, cancellationToken);
        try { await gameStore.SaveChangesAsync(cancellationToken); }
        catch (DomainException exception) when (exception.Code == "game.creation_command_conflict" && request.CommandId is Guid replayCommandId)
        {
            var replay = await gameStore.FindByCreationCommandAsync(playerId, replayCommandId, cancellationToken);
            if (replay is not null) return await MapAsync(replay, cancellationToken);
            throw;
        }
        return await MapAsync(game, cancellationToken);
    }

    public async Task<GameDto> GetAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);
        game.ExpireClockIfNeeded(clock.UtcNow);
        if (game.Status != GameStatus.Active)
        {
            await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
            await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
            try
            {
                await gameStore.SaveChangesAsync(cancellationToken);
            }
            catch (DomainException exception) when (exception.Code == "game.settlement_conflict")
            {
                return await MapAsync(await GetGameAsync(gameId, cancellationToken), cancellationToken);
            }
            var snapshot = await MapAsync(game, cancellationToken);
            await gameRealtime.PublishUpdatedAsync(snapshot, cancellationToken);
            return snapshot;
        }
        return await MapAsync(game, cancellationToken);
    }

    public async Task<IReadOnlyCollection<GameDto>> ListMineAsync(Guid playerId, CancellationToken cancellationToken)
    {
        var games = await gameStore.ListByPlayerAsync(playerId, cancellationToken);
        var results = new List<GameDto>(games.Count);
        // The stores share a scoped DbContext; keep the small, bounded projection sequential.
        foreach (var game in games) results.Add(await MapAsync(game, cancellationToken));
        return results;
    }

    /// <summary>Used by the authoritative clock worker; it never bypasses the aggregate's timeout rule.</summary>
    public async Task<bool> ExpireIfRequiredAsync(Guid gameId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        if (!game.ExpireClockIfNeeded(clock.UtcNow)) return false;
        await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
        await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
        try
        {
            await gameStore.SaveChangesAsync(cancellationToken);
        }
        catch (DomainException exception) when (exception.Code is "game.concurrent_update" or "game.settlement_conflict")
        {
            return false;
        }
        await gameRealtime.PublishUpdatedAsync(await MapAsync(game, cancellationToken), cancellationToken);
        return true;
    }

    public async Task<GameDto> MoveAsync(
        Guid gameId,
        Guid playerId,
        MakeGameMoveRequest request,
        CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);

        if (game.ExpireClockIfNeeded(clock.UtcNow))
        {
            await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
            await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
            await gameStore.SaveChangesAsync(cancellationToken);
            var expiredSnapshot = await MapAsync(game, cancellationToken);
            await gameRealtime.PublishUpdatedAsync(expiredSnapshot, cancellationToken);
            return expiredSnapshot;
        }

        // Persist the authoritative elapsed-time snapshot before chess-rule validation.
        // An illegal, stale or otherwise rejected command must never discard elapsed
        // time simply because no move was recorded by that request.
        await gameStore.SaveChangesAsync(cancellationToken);

        var existing = game.Moves.FirstOrDefault(item => item.CommandId == request.CommandId);
        if (existing is not null)
        {
            if (existing.PlayerId != playerId ||
                existing.Ply - 1 != request.ExpectedPly ||
                !string.Equals(existing.From, request.From, StringComparison.Ordinal) ||
                !string.Equals(existing.To, request.To, StringComparison.Ordinal) ||
                !string.Equals(existing.Promotion, request.Promotion, StringComparison.OrdinalIgnoreCase))
            {
                throw new DomainException("game.command_conflict", "The command identifier cannot be reused for a different move.");
            }

            return await MapAsync(game, cancellationToken);
        }

        var move = rulesEngine.ApplyMove(game.CurrentFen, request.From, request.To, request.Promotion, game.Variant);
        if (!move.IsGameOver && GameVariants.TryGetKingOfTheHillWinner(game.Variant, move.FenAfter, out var hillWinner))
        {
            move = move with { IsGameOver = true, Result = hillWinner == 'w' ? "1-0" : "0-1", TerminationReason = "KingOfTheHill" };
        }
        if (!move.IsGameOver && GameVariants.IsThreeCheckWin(game.Variant, game.Moves.Select(item => item.San), move.San))
        {
            var whiteMoved = game.ExpectedPly % 2 == 0;
            move = move with { IsGameOver = true, Result = whiteMoved ? "1-0" : "0-1", TerminationReason = "ThreeCheck" };
        }
        if (!move.IsGameOver && IsThreefoldRepetition(game, move.FenAfter))
        {
            move = move with { IsGameOver = true, Result = "1/2-1/2", TerminationReason = "ThreefoldRepetition" };
        }
        game.RecordValidatedMove(
            request.CommandId,
            playerId,
            request.ExpectedPly,
            request.From,
            request.To,
            request.Promotion,
            move.San,
            move.FenAfter,
            move.PgnAfter,
            clock.UtcNow,
            move.IsGameOver,
            move.Result,
            ParseIncrementMs(game.TimeControl),
            move.TerminationReason);

        await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
        await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
        try
        {
            await gameStore.SaveChangesAsync(cancellationToken);
        }
        catch (DomainException exception) when (exception.Code is "game.concurrent_update" or "game.command_conflict" or "game.settlement_conflict")
        {
            var persisted = await GetGameAsync(gameId, cancellationToken);
            if (exception.Code == "game.settlement_conflict" && persisted.Status == GameStatus.Finished) return await MapAsync(persisted, cancellationToken);
            var persistedCommand = persisted.Moves.FirstOrDefault(item => item.CommandId == request.CommandId);
            if (persistedCommand?.PlayerId == playerId) return await MapAsync(persisted, cancellationToken);
            throw;
        }
        var snapshot = await MapAsync(game, cancellationToken);
        await gameRealtime.PublishUpdatedAsync(snapshot, cancellationToken);
        return snapshot;
    }

    public async Task<GameDto> ResignAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);

        // A client may retry after the server committed the resignation but the response was
        // interrupted. Return the authoritative terminal snapshot instead of turning that
        // recovery retry into a conflict; settlement remains idempotent by its durable keys.
        if (game.Status == GameStatus.Finished)
        {
            await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
            await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
            try
            {
                await gameStore.SaveChangesAsync(cancellationToken);
            }
            catch (DomainException exception) when (exception.Code == "game.settlement_conflict")
            {
                return await MapAsync(await GetGameAsync(gameId, cancellationToken), cancellationToken);
            }
            return await MapAsync(game, cancellationToken);
        }

        if (!game.ExpireClockIfNeeded(clock.UtcNow))
        {
            game.Resign(playerId, clock.UtcNow);
        }

        await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
        await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
        try
        {
            await gameStore.SaveChangesAsync(cancellationToken);
        }
        catch (DomainException exception) when (exception.Code is "game.concurrent_update" or "game.settlement_conflict")
        {
            var persisted = await GetGameAsync(gameId, cancellationToken);
            if (persisted.Status == GameStatus.Finished) return await MapAsync(persisted, cancellationToken);
            throw;
        }
        var snapshot = await MapAsync(game, cancellationToken);
        await gameRealtime.PublishUpdatedAsync(snapshot, cancellationToken);
        return snapshot;
    }

    public async Task<GameDto> CancelBeforeFirstMoveAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);

        // Tournament pairings have their own settlement and standings lifecycle. They cannot be
        // silently annulled from the player board, even before the first move.
        if (await gameStore.IsTournamentGameAsync(gameId, cancellationToken))
            throw new DomainException("game.tournament_cancellation_forbidden", "Tournament games cannot be cancelled from the player board.");

        if (game.Status == GameStatus.Cancelled) return await MapAsync(game, cancellationToken);
        if (game.Status != GameStatus.Active)
            throw new DomainException("game.cannot_cancel", "Only an active game can be cancelled.");

        if (game.ExpireClockIfNeeded(clock.UtcNow))
        {
            await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
            await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
            await gameStore.SaveChangesAsync(cancellationToken);
            var expiredSnapshot = await MapAsync(game, cancellationToken);
            await gameRealtime.PublishUpdatedAsync(expiredSnapshot, cancellationToken);
            return expiredSnapshot;
        }

        game.CancelBeforeFirstMove(clock.UtcNow);
        try
        {
            await gameStore.SaveChangesAsync(cancellationToken);
        }
        catch (DomainException exception) when (exception.Code == "game.concurrent_update")
        {
            var persisted = await GetGameAsync(gameId, cancellationToken);
            if (persisted.Status == GameStatus.Cancelled) return await MapAsync(persisted, cancellationToken);
            throw;
        }

        var snapshot = await MapAsync(game, cancellationToken);
        await gameRealtime.PublishUpdatedAsync(snapshot, cancellationToken);
        return snapshot;
    }

    public async Task<GameDto> OfferDrawAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);
        if (game.ExpireClockIfNeeded(clock.UtcNow)) return await SettleAndPublishAsync(game, cancellationToken);

        game.OfferDraw(playerId, clock.UtcNow);
        return await SaveAndPublishAsync(game, cancellationToken);
    }

    public async Task<GameDto> AcceptDrawAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);
        if (game.ExpireClockIfNeeded(clock.UtcNow)) return await SettleAndPublishAsync(game, cancellationToken);

        game.AcceptDraw(playerId, clock.UtcNow);
        return await SettleAndPublishAsync(game, cancellationToken);
    }

    public async Task<GameDto> DeclineDrawAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);
        if (game.ExpireClockIfNeeded(clock.UtcNow)) return await SettleAndPublishAsync(game, cancellationToken);

        game.DeclineDraw(playerId);
        return await SaveAndPublishAsync(game, cancellationToken);
    }

    public async Task<GameDto> WithdrawDrawAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var game = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(game, playerId);
        if (game.ExpireClockIfNeeded(clock.UtcNow)) return await SettleAndPublishAsync(game, cancellationToken);

        game.WithdrawDraw(playerId);
        return await SaveAndPublishAsync(game, cancellationToken);
    }

    public async Task<GameDto> CreateRematchAsync(Guid gameId, Guid playerId, CancellationToken cancellationToken)
    {
        var finished = await GetGameAsync(gameId, cancellationToken);
        EnsureParticipant(finished, playerId);
        if (finished.Status != GameStatus.Finished) throw new DomainException("game.rematch_not_available", "A rematch is available only after the game finishes.");
        var existing = await gameStore.FindRematchAsync(finished.Id, cancellationToken);
        if (existing is not null) return await MapAsync(existing, cancellationToken);
        var rematch = Game.Create(finished.BlackPlayerId, finished.WhitePlayerId, finished.Variant, finished.TimeControl, ParseInitialTime(finished.TimeControl), finished.InitialFen, clock.UtcNow, finished.Id, origin: "Rematch", isRated: finished.IsRated);
        await gameStore.AddAsync(rematch, cancellationToken);
        try
        {
            await gameStore.SaveChangesAsync(cancellationToken);
        }
        catch (DomainException exception) when (exception.Code == "game.rematch_conflict")
        {
            var concurrentRematch = await gameStore.FindRematchAsync(finished.Id, cancellationToken);
            if (concurrentRematch is not null) return await MapAsync(concurrentRematch, cancellationToken);
            throw;
        }
        return await MapAsync(rematch, cancellationToken);
    }

    private async Task<Game> GetGameAsync(Guid gameId, CancellationToken cancellationToken) =>
        await gameStore.FindByIdAsync(gameId, cancellationToken)
        ?? throw new DomainException("game.not_found", "The requested game does not exist.");

    private async Task<GameDto> SaveAndPublishAsync(Game game, CancellationToken cancellationToken)
    {
        await gameStore.SaveChangesAsync(cancellationToken);
        var snapshot = await MapAsync(game, cancellationToken);
        await gameRealtime.PublishUpdatedAsync(snapshot, cancellationToken);
        return snapshot;
    }

    private async Task<GameDto> SettleAndPublishAsync(Game game, CancellationToken cancellationToken)
    {
        await ratingService.ApplyCompletedGameAsync(game, cancellationToken);
        await tournamentOperations.SettleCompletedGameAsync(game, cancellationToken);
        return await SaveAndPublishAsync(game, cancellationToken);
    }

    private static void EnsureParticipant(Game game, Guid playerId)
    {
        if (game.WhitePlayerId != playerId && game.BlackPlayerId != playerId)
        {
            throw new DomainException("game.not_participant", "Only game participants may access this game.");
        }
    }

    private static long ParseInitialTime(string timeControl)
    {
        var parts = timeControl.Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out var minutes) ||
            !int.TryParse(parts[1], out var incrementSeconds) ||
            minutes is < 1 or > 180 ||
            incrementSeconds is < 0 or > 180)
        {
            throw new DomainException("game.invalid_time_control", "Time control must use minutes+increment within the supported range.");
        }

        return checked(minutes * 60_000L);
    }

    private static long ParseIncrementMs(string timeControl) => checked(long.Parse(timeControl.Split('+', StringSplitOptions.TrimEntries)[1], CultureInfo.InvariantCulture) * 1000L);

    private static bool IsThreefoldRepetition(Game game, string fenAfter)
    {
        var candidate = PositionKey(fenAfter);
        return new[] { game.InitialFen }
            .Concat(game.Moves.Select(item => item.FenAfter))
            .Append(fenAfter)
            .Count(fen => string.Equals(PositionKey(fen), candidate, StringComparison.Ordinal)) >= 3;
    }

    // The first four FEN fields are the repetition identity: piece placement,
    // side to move, castling rights and en-passant availability. Half/full move
    // clocks intentionally do not distinguish positions for this rule.
    private static string PositionKey(string fen) => string.Join(' ', fen.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(4));

    private async Task<GameDto> MapAsync(Game game, CancellationToken cancellationToken)
    {
        var white = await identityStore.FindUserByIdAsync(game.WhitePlayerId, cancellationToken);
        var black = await identityStore.FindUserByIdAsync(game.BlackPlayerId, cancellationToken);
        var whiteAppearance = await identityStore.FindPreferencesAsync(game.WhitePlayerId, cancellationToken);
        var blackAppearance = await identityStore.FindPreferencesAsync(game.BlackPlayerId, cancellationToken);
        var tournament = await gameStore.FindTournamentContextAsync(game.Id, cancellationToken);
        var ratingChanges = game.Status == GameStatus.Finished && game.IsRated
            ? await ratingService.GetGameRatingChangesAsync(game.Id, cancellationToken)
            : new Dictionary<Guid, GameRatingChangeDto>();
        return new GameDto(
            game.Id,
            game.WhitePlayerId,
            game.BlackPlayerId,
            MapParticipant(game.WhitePlayerId, white),
            MapParticipant(game.BlackPlayerId, black),
            MapBoardAppearance(whiteAppearance),
            MapBoardAppearance(blackAppearance),
            game.Variant,
            game.TimeControl,
            string.IsNullOrWhiteSpace(game.Origin) ? "Direct" : game.Origin,
            game.IsRated,
            tournament?.TournamentId,
            tournament?.TournamentName,
            game.Status.ToString(),
            game.InitialFen,
            game.CurrentFen,
            game.Pgn,
            game.ExpectedPly,
            game.ExpectedPly % 2 == 0 ? "White" : "Black",
            game.Moves.OrderByDescending(item => item.Ply).Select(item => (DateTimeOffset?)item.CreatedAtUtc).FirstOrDefault(),
            game.Revision,
            game.Result,
            game.TerminationReason,
            game.DrawOfferByPlayerId,
            game.DrawOfferCreatedAtUtc,
            game.WhiteTimeMs,
            game.BlackTimeMs,
            game.ClockStartedAtUtc,
            game.IsClockPaused,
            game.ClockPausedAtUtc,
            game.CreatedAtUtc,
            game.StartedAtUtc,
            game.FinishedAtUtc,
            game.Moves.OrderBy(item => item.Ply)
                .Select(item => new GameMoveDto(
                    item.Ply,
                    item.PlayerId,
                    item.From,
                    item.To,
                    item.Promotion,
                    item.San,
                    item.FenAfter,
                    item.CreatedAtUtc))
                .ToArray(),
            ratingChanges.GetValueOrDefault(game.WhitePlayerId),
            ratingChanges.GetValueOrDefault(game.BlackPlayerId));
    }

    private static GameParticipantDto MapParticipant(Guid playerId, Chess.Domain.Identity.UserAccount? player) =>
        new(playerId, player?.DisplayName ?? $"Jugador {playerId.ToString("N")[..8]}", player?.PublicAvatarUrl);

    private static GameBoardAppearanceDto MapBoardAppearance(Chess.Domain.Identity.UserPreference? preference) =>
        new(preference?.BoardThemeId, preference?.BoardBorderThemeId, preference?.PieceCollectionId, preference?.PieceVariantId, preference?.PieceSize ?? 1m, preference?.BoardCoordinates.ToString() ?? "Outer");
}
