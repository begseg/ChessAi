using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Games;
using Chess.Domain.Identity;

namespace Chess.Application.Games;

public sealed class GameChallengeService(IGameChallengeStore challengeStore, IGameStore gameStore, IIdentityStore identityStore, INotificationWriter notifications, IChessRulesEngine chessRules, IRatingService ratings, IClock clock, IGameConfigurationPolicy? gameConfigurationPolicy = null)
{
    private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";

    public async Task<IReadOnlyCollection<PlayerDirectoryEntryDto>> FindPlayersAsync(Guid actorUserId, string? search, bool onlineOnly, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var candidates = await identityStore.ListActiveUsersAsync(actorUserId, search, ct);
        var result = new List<PlayerDirectoryEntryDto>();
        foreach (var candidate in candidates)
        {
            // A directory row is intentionally an invitation capability, not a public
            // presence feed: players already reserved by a live game are not exposed.
            if (await gameStore.HasActiveGameForUserAsync(candidate.Id, ct)) continue;
            var isOnline = (await identityStore.ListActiveRefreshSessionsForUserAsync(candidate.Id, now, ct)).Count > 0;
            if (!onlineOnly || isOnline) result.Add(new PlayerDirectoryEntryDto(candidate.Id, candidate.DisplayName, isOnline));
        }
        return result.OrderByDescending(item => item.IsOnline).ThenBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public async Task<GameChallengeDto> CreateAsync(Guid actorUserId, CreateGameChallengeRequest request, CancellationToken ct)
    {
        var challenger = await RequireActiveUser(actorUserId, ct);
        var opponent = await RequireActiveUser(request.OpponentUserId, ct);
        if (await identityStore.IsChallengeBlockedAsync(challenger.Id, opponent.Id, ct)) throw new DomainException("challenge.player_blocked", "The selected player is not available.");
        await EnsureAvailableForChallengeAsync(challenger.Id, opponent.Id, ct);
        var now = clock.UtcNow;
        var timeControl = ValidateTimeControl(request.TimeControl); var variant = GameVariants.NormalizeSupported(request.Variant);
        if (gameConfigurationPolicy is not null)
        {
            await gameConfigurationPolicy.EnsureActiveTimeControlAsync(timeControl, ct);
            await gameConfigurationPolicy.EnsureActiveVariantAsync(variant, ct);
        }
        var initialFen = ValidateInitialFen(variant, request.InitialFen);
        var existing = await challengeStore.FindPendingAsync(actorUserId, opponent.Id, timeControl, variant, now, ct);
        if (existing is not null) return Map(existing, challenger, opponent);
        var challenge = GameChallenge.Create(actorUserId, opponent.Id, timeControl, variant, now, now.AddMinutes(30), initialFen);
        await challengeStore.AddAsync(challenge, ct);
        await QueueChallengeRequestedAsync(challenge, challenger, opponent, false, ct);
        try
        {
            await challengeStore.SaveChangesAsync(ct);
        }
        catch (DomainException exception) when (exception.Code == "challenge.duplicate")
        {
            // The filtered unique index is the cross-process idempotency boundary. A
            // concurrent request that lost that race must receive the durable request,
            // rather than exposing a transient persistence conflict to the player.
            var concurrent = await challengeStore.FindPendingAsync(actorUserId, opponent.Id, timeControl, variant, now, ct);
            if (concurrent is not null) return Map(concurrent, challenger, opponent);
            throw;
        }
        return Map(challenge, challenger, opponent);
    }

    public async Task<GameChallengeDto> CreateOpenAsync(Guid actorUserId, CreateOpenGameChallengeRequest request, CancellationToken ct)
    {
        var challenger = await RequireActiveUser(actorUserId, ct);
        if (await gameStore.HasActiveGameForUserAsync(actorUserId, ct))
            throw new DomainException("challenge.player_busy", "The player is already in an active game.");
        var now = clock.UtcNow;
        var existing = await challengeStore.FindPendingOpenAsync(actorUserId, now, ct);
        if (existing is not null) return Map(existing, challenger, null);
        var timeControl = ValidateTimeControl(request.TimeControl);
        var variant = GameVariants.NormalizeSupported(request.Variant);
        if (GameVariants.AllowsCustomInitialFen(variant))
            throw new DomainException("challenge.open_variant_not_supported", "Handicap challenges require a direct invitation.");
        if (gameConfigurationPolicy is not null)
        {
            await gameConfigurationPolicy.EnsureActiveTimeControlAsync(timeControl, ct);
            await gameConfigurationPolicy.EnsureActiveVariantAsync(variant, ct);
        }
        var currentRating = (await ratings.GetPersonalStandardRatingAsync(actorUserId, ct)).Rating;
        int? minimumRating = request.MinimumRatingDelta is null or 0 ? null : Math.Max(0, currentRating + request.MinimumRatingDelta.Value);
        int? maximumRating = request.MaximumRatingDelta is null or 0 ? null : Math.Min(4000, currentRating + request.MaximumRatingDelta.Value);
        var challenge = GameChallenge.CreateOpen(actorUserId, timeControl, variant, minimumRating, maximumRating, now, now.AddMinutes(30));
        await challengeStore.AddAsync(challenge, ct);
        try { await challengeStore.SaveChangesAsync(ct); }
        catch (DomainException exception) when (exception.Code == "challenge.duplicate")
        {
            var concurrent = await challengeStore.FindPendingOpenAsync(actorUserId, now, ct);
            if (concurrent is not null) return Map(concurrent, challenger, null);
            throw;
        }
        return Map(challenge, challenger, null);
    }

    public async Task<GameChallengeDto> CreateRematchAsync(Guid actorUserId, Guid originalGameId, CancellationToken ct)
    {
        var original = await gameStore.FindByIdAsync(originalGameId, ct) ?? throw new DomainException("game.not_found", "The requested game does not exist.");
        EnsureParticipant(original, actorUserId);
        if (original.Status != GameStatus.Finished) throw new DomainException("game.rematch_not_available", "A rematch is available only after the game finishes.");
        // Tournament pairings belong to their own round/standing lifecycle. Legacy only
        // exposes player rematches for ordinary two-player games.
        if (await gameStore.IsTournamentGameAsync(originalGameId, ct))
            throw new DomainException("game.tournament_rematch_forbidden", "Tournament games cannot create a player rematch.");
        if (await gameStore.FindRematchAsync(original.Id, ct) is not null) throw new DomainException("game.rematch_already_created", "A rematch has already been created for this game.");

        var now = clock.UtcNow;
        var existing = await challengeStore.FindPendingRematchAsync(original.Id, now, ct);
        if (existing is not null) return await MapWithUsers(existing, ct);

        var opponentId = original.WhitePlayerId == actorUserId ? original.BlackPlayerId : original.WhitePlayerId;
        var challenger = await RequireActiveUser(actorUserId, ct);
        var opponent = await RequireActiveUser(opponentId, ct);
        if (await identityStore.IsChallengeBlockedAsync(challenger.Id, opponent.Id, ct)) throw new DomainException("challenge.player_blocked", "The selected player is not available.");
        await EnsureAvailableForChallengeAsync(challenger.Id, opponent.Id, ct);
        var pendingDirectChallenge = await challengeStore.FindPendingAsync(actorUserId, opponentId, original.TimeControl, original.Variant, now, ct);
        if (pendingDirectChallenge is not null) throw new DomainException("game.rematch_challenge_pending", "A pending challenge already exists for these players.");

        var initialFen = string.Equals(original.Variant, "handicap", StringComparison.OrdinalIgnoreCase)
            ? original.InitialFen
            : null;
        var request = GameChallenge.CreateRematch(actorUserId, opponentId, original.Id, original.TimeControl, original.Variant, now, now.AddMinutes(30), initialFen);
        await challengeStore.AddAsync(request, ct);
        await QueueChallengeRequestedAsync(request, challenger, opponent, true, ct);
        try
        {
            await challengeStore.SaveChangesAsync(ct);
        }
        catch (DomainException exception) when (exception.Code == "challenge.duplicate")
        {
            var concurrent = await challengeStore.FindPendingRematchAsync(original.Id, now, ct);
            if (concurrent is not null) return await MapWithUsers(concurrent, ct);
            throw;
        }
        return Map(request, challenger, opponent);
    }

    public async Task<IReadOnlyCollection<GameChallengeDto>> ListMineAsync(Guid actorUserId, CancellationToken ct)
    {
        var actor = await RequireActiveUser(actorUserId, ct);
        var challenges = await challengeStore.ListForPlayerAsync(actorUserId, ct);
        var participantIds = challenges.SelectMany(item => new[] { item.ChallengerUserId, item.OpponentUserId ?? Guid.Empty }).Distinct().Where(id => id != Guid.Empty && id != actorUserId).ToArray();
        var names = new Dictionary<Guid, string>();
        foreach (var participantId in participantIds)
        {
            var participant = await identityStore.FindUserByIdAsync(participantId, ct);
            if (participant is not null) names[participant.Id] = participant.DisplayName;
        }
        return challenges.Select(challenge => new GameChallengeDto(challenge.Id, challenge.ChallengerUserId, challenge.ChallengerUserId == actorUserId ? actor.DisplayName : names.GetValueOrDefault(challenge.ChallengerUserId, "Cuenta no disponible"), challenge.OpponentUserId, challenge.OpponentUserId == actorUserId ? actor.DisplayName : challenge.OpponentUserId is { } opponentId ? names.GetValueOrDefault(opponentId, "Cuenta no disponible") : null, challenge.TimeControl, challenge.Variant, EffectiveStatus(challenge, clock.UtcNow), challenge.GameId, challenge.RematchOfGameId, challenge.CreatedAtUtc, challenge.ExpiresAtUtc, challenge.RespondedAtUtc, InitialFen: challenge.InitialFen, MinimumRating: challenge.MinimumRating, MaximumRating: challenge.MaximumRating, IsOpen: challenge.IsOpen)).ToArray();
    }

    public async Task<IReadOnlyCollection<GameChallengeDto>> ListAvailableAsync(Guid actorUserId, CancellationToken ct)
    {
        _ = await RequireActiveUser(actorUserId, ct);
        var currentRating = (await ratings.GetPersonalStandardRatingAsync(actorUserId, ct)).Rating;
        var available = await challengeStore.ListAvailableOpenAsync(actorUserId, clock.UtcNow, ct);
        var visible = new List<GameChallenge>();
        foreach (var challenge in available)
        {
            if (challenge.MinimumRating is { } minimum && currentRating < minimum) continue;
            if (challenge.MaximumRating is { } maximum && currentRating > maximum) continue;
            if (await identityStore.IsChallengeBlockedAsync(actorUserId, challenge.ChallengerUserId, ct)) continue;
            if (await gameStore.HasActiveGameForUserAsync(challenge.ChallengerUserId, ct)) continue;
            visible.Add(challenge);
        }
        return await MapWithDisplayNames(visible, ct);
    }

    public async Task<IReadOnlyCollection<GameChallengeDto>> ListForAdministrationAsync(CancellationToken ct) =>
        await MapWithDisplayNames(await challengeStore.ListForAdministrationAsync(ct), ct);

    public Task<GameChallengeDto> CancelForAdministrationAsync(Guid challengeId, CancellationToken ct) =>
        CancelForAdministrationAsync(challengeId, Guid.Empty, "Legacy administrative cancellation", ct);

    public async Task<GameChallengeDto> CancelForAdministrationAsync(Guid challengeId, Guid administratorUserId, string reason, CancellationToken ct)
    {
        var challenge = await GetChallenge(challengeId, ct);
        if (administratorUserId == Guid.Empty) challenge.CancelAdministratively(clock.UtcNow);
        else challenge.CancelAdministratively(administratorUserId, reason, clock.UtcNow);
        try { await challengeStore.SaveChangesAsync(ct); }
        catch (DomainException exception) when (exception.Code == "challenge.concurrent_update")
        {
            var persisted = await GetChallenge(challengeId, ct);
            if (persisted.Status == GameChallengeStatus.Cancelled) return (await MapWithDisplayNames([persisted], ct)).Single();
            throw;
        }
        return (await MapWithDisplayNames([challenge], ct)).Single();
    }

    public async Task<ExpireGameChallengesResultDto> ExpirePendingForAdministrationAsync(CancellationToken ct)
    {
        var expired = await challengeStore.ListExpiredPendingAsync(clock.UtcNow, ct);
        foreach (var challenge in expired) challenge.Expire(clock.UtcNow);
        if (expired.Count > 0) await challengeStore.SaveChangesAsync(ct);
        return new ExpireGameChallengesResultDto(expired.Count);
    }

    public async Task<GameChallengeDto> AcceptAsync(Guid actorUserId, Guid challengeId, CancellationToken ct)
    {
        var challenge = await GetChallenge(challengeId, ct); var now = clock.UtcNow;
        if (challenge.Status == GameChallengeStatus.Accepted && challenge.OpponentUserId == actorUserId && challenge.GameId is not null) return await MapWithUsers(challenge, ct);
        await EnsurePending(challenge, now, ct);
        var challenger = await RequireActiveUser(challenge.ChallengerUserId, ct);
        if (challenge.IsOpen)
        {
            var actorRating = (await ratings.GetPersonalStandardRatingAsync(actorUserId, ct)).Rating;
            if (challenge.MinimumRating is { } minimum && actorRating < minimum || challenge.MaximumRating is { } maximum && actorRating > maximum)
                throw new DomainException("challenge.rating_out_of_range", "Your rating is outside the challenge range.");
            if (await identityStore.IsChallengeBlockedAsync(challenger.Id, actorUserId, ct))
                throw new DomainException("challenge.player_blocked", "The selected player is not available.");
        }
        var opponent = await RequireActiveUser(challenge.OpponentUserId ?? actorUserId, ct);
        await EnsureAvailableForChallengeAsync(challenger.Id, opponent.Id, ct);
        var game = challenge.RematchOfGameId is { } originalGameId
            ? await CreateRematchGameAsync(originalGameId, challenger.Id, opponent.Id, now, ct)
            : Game.Create(challenger.Id, opponent.Id, challenge.Variant, challenge.TimeControl, ParseInitialTime(challenge.TimeControl), challenge.InitialFen ?? InitialFen, now, origin: "Challenge", isRated: challenge.InitialFen is null);
        challenge.Accept(actorUserId, game.Id, now);
        await gameStore.AddAsync(game, ct);
        await notifications.EnqueueAsync(challenger.Id, challenge.RematchOfGameId is null ? "game.challenge_accepted" : "game.rematch_accepted", challenge.RematchOfGameId is null ? "Desafío aceptado" : "Revancha aceptada", $"{opponent.DisplayName} aceptó tu {(challenge.RematchOfGameId is null ? "desafío" : "solicitud de revancha")}.", $"/jugar/partidas/{game.Id}", now, ct);
        try
        {
            await gameStore.SaveChangesAsync(ct);
        }
        catch (DomainException exception) when (exception.Code is "challenge.concurrent_update" or "game.concurrent_update" or "game.rematch_conflict")
        {
            var persisted = await GetChallenge(challengeId, ct);
            if (persisted.Status == GameChallengeStatus.Accepted && persisted.GameId is not null) return await MapWithUsers(persisted, ct);
            throw;
        }
        return Map(challenge, challenger, opponent);
    }

    public async Task<GameChallengeDto> DeclineAsync(Guid actorUserId, Guid challengeId, CancellationToken ct)
    {
        var challenge = await GetChallenge(challengeId, ct); var now = clock.UtcNow;
        if (challenge.Status == GameChallengeStatus.Declined && challenge.OpponentUserId == actorUserId) return await MapWithUsers(challenge, ct);
        await EnsurePending(challenge, now, ct);
        var challenger = await RequireActiveUser(challenge.ChallengerUserId, ct);
        var opponent = await RequireActiveUser(challenge.OpponentUserId ?? throw new DomainException("challenge.open_cannot_decline", "An open challenge can only be played or cancelled."), ct);
        challenge.Decline(actorUserId, now);
        await notifications.EnqueueAsync(challenger.Id, challenge.RematchOfGameId is null ? "game.challenge_declined" : "game.rematch_declined", challenge.RematchOfGameId is null ? "Desafío rechazado" : "Revancha rechazada", $"{opponent.DisplayName} rechazó tu {(challenge.RematchOfGameId is null ? "desafío" : "solicitud de revancha")}.", $"/jugar/partidas/{challenge.RematchOfGameId ?? challenge.Id}", now, ct);
        await challengeStore.SaveChangesAsync(ct);
        return Map(challenge, challenger, opponent);
    }

    public async Task<GameChallengeDto> CancelAsync(Guid actorUserId, Guid challengeId, CancellationToken ct)
    {
        var challenge = await GetChallenge(challengeId, ct); var now = clock.UtcNow;
        challenge.Cancel(actorUserId, now);
        try
        {
            await challengeStore.SaveChangesAsync(ct);
        }
        catch (DomainException exception) when (exception.Code == "challenge.concurrent_update")
        {
            var persisted = await GetChallenge(challengeId, ct);
            if (persisted.Status == GameChallengeStatus.Cancelled && persisted.ChallengerUserId == actorUserId) return await MapWithUsers(persisted, ct);
            throw;
        }
        return await MapWithUsers(challenge, ct);
    }

    private async Task<GameChallenge> GetChallenge(Guid id, CancellationToken ct) => await challengeStore.FindByIdAsync(id, ct) ?? throw new DomainException("challenge.not_found", "The requested challenge does not exist.");
    private async Task<UserAccount> RequireActiveUser(Guid userId, CancellationToken ct)
    {
        var user = await identityStore.FindUserByIdAsync(userId, ct);
        if (user is null || !user.IsActive) throw new DomainException("challenge.player_unavailable", "The selected player is not available.");
        return user;
    }
    private async Task EnsurePending(GameChallenge challenge, DateTimeOffset now, CancellationToken ct)
    {
        if (challenge.IsPendingAt(now)) return;
        challenge.Expire(now);
        await challengeStore.SaveChangesAsync(ct);
        throw new DomainException("challenge.not_pending", "This challenge is no longer pending.");
    }
    private async Task EnsureAvailableForChallengeAsync(Guid challengerUserId, Guid opponentUserId, CancellationToken ct)
    {
        if (await gameStore.HasActiveGameForUserAsync(challengerUserId, ct) || await gameStore.HasActiveGameForUserAsync(opponentUserId, ct))
            throw new DomainException("challenge.player_busy", "A player is already in an active game.");
    }
    private Task QueueChallengeRequestedAsync(GameChallenge challenge, UserAccount challenger, UserAccount opponent, bool isRematch, CancellationToken ct) =>
        notifications.EnqueueAsync(opponent.Id, isRematch ? "game.rematch_requested" : "game.challenge_requested", isRematch ? "Revancha solicitada" : "Nuevo desafío", isRematch ? $"{challenger.DisplayName} quiere jugar una revancha contigo." : $"{challenger.DisplayName} te invitó a jugar una partida.", isRematch ? $"/jugar/partidas/{challenge.RematchOfGameId}" : "/jugar", challenge.CreatedAtUtc, ct);
    private async Task<GameChallengeDto> MapWithUsers(GameChallenge challenge, CancellationToken ct) => Map(challenge, await RequireActiveUser(challenge.ChallengerUserId, ct), challenge.OpponentUserId is { } opponentId ? await RequireActiveUser(opponentId, ct) : null);
    private async Task<IReadOnlyCollection<GameChallengeDto>> MapWithDisplayNames(IReadOnlyCollection<GameChallenge> challenges, CancellationToken ct)
    {
        var names = new Dictionary<Guid, string>();
        foreach (var participantId in challenges.SelectMany(item => new[] { item.ChallengerUserId, item.OpponentUserId ?? Guid.Empty, item.AdministrativelyCancelledByUserId ?? Guid.Empty }).Where(id => id != Guid.Empty).Distinct())
        {
            var participant = await identityStore.FindUserByIdAsync(participantId, ct);
            if (participant is not null) names[participant.Id] = participant.DisplayName;
        }
        return challenges.Select(item => new GameChallengeDto(item.Id, item.ChallengerUserId, names.GetValueOrDefault(item.ChallengerUserId, "Cuenta no disponible"), item.OpponentUserId, item.OpponentUserId is { } opponentId ? names.GetValueOrDefault(opponentId, "Cuenta no disponible") : null, item.TimeControl, item.Variant, EffectiveStatus(item, clock.UtcNow), item.GameId, item.RematchOfGameId, item.CreatedAtUtc, item.ExpiresAtUtc, item.RespondedAtUtc, item.AdministrativeCancellationReason, item.AdministrativelyCancelledByUserId is { } administrator ? names.GetValueOrDefault(administrator, "Cuenta no disponible") : null, item.InitialFen, item.MinimumRating, item.MaximumRating, item.IsOpen)).ToArray();
    }
    private async Task<Game> CreateRematchGameAsync(Guid originalGameId, Guid challengerId, Guid opponentId, DateTimeOffset now, CancellationToken ct)
    {
        var original = await gameStore.FindByIdAsync(originalGameId, ct) ?? throw new DomainException("game.not_found", "The requested game does not exist.");
        if (original.Status != GameStatus.Finished || (challengerId != original.WhitePlayerId && challengerId != original.BlackPlayerId) || (opponentId != original.WhitePlayerId && opponentId != original.BlackPlayerId))
            throw new DomainException("game.rematch_not_available", "The rematch request is no longer valid.");
        if (await gameStore.IsTournamentGameAsync(originalGameId, ct))
            throw new DomainException("game.tournament_rematch_forbidden", "Tournament games cannot create a player rematch.");
        if (await gameStore.FindRematchAsync(original.Id, ct) is not null) throw new DomainException("game.rematch_already_created", "A rematch has already been created for this game.");
        return Game.Create(original.BlackPlayerId, original.WhitePlayerId, original.Variant, original.TimeControl, ParseInitialTime(original.TimeControl), original.InitialFen, now, original.Id, origin: "Rematch", isRated: original.IsRated);
    }

    private static void EnsureParticipant(Game game, Guid actorUserId)
    {
        if (actorUserId != game.WhitePlayerId && actorUserId != game.BlackPlayerId)
            throw new DomainException("game.not_participant", "Only game participants may request a rematch.");
    }
    private static GameChallengeDto Map(GameChallenge challenge, UserAccount challenger, UserAccount? opponent) => new(challenge.Id, challenge.ChallengerUserId, challenger.DisplayName, challenge.OpponentUserId, opponent?.DisplayName, challenge.TimeControl, challenge.Variant, EffectiveStatus(challenge, DateTimeOffset.UtcNow), challenge.GameId, challenge.RematchOfGameId, challenge.CreatedAtUtc, challenge.ExpiresAtUtc, challenge.RespondedAtUtc, InitialFen: challenge.InitialFen, MinimumRating: challenge.MinimumRating, MaximumRating: challenge.MaximumRating, IsOpen: challenge.IsOpen);

    private string? ValidateInitialFen(string variant, string? initialFen)
    {
        var normalized = string.IsNullOrWhiteSpace(initialFen) ? null : initialFen.Trim();
        if (!GameVariants.AllowsCustomInitialFen(variant))
        {
            if (normalized is not null) throw new DomainException("challenge.initial_fen_not_allowed", "Only Handicap challenges may define an initial FEN.");
            return null;
        }
        // In the legacy editor, an untouched Handicap board intentionally
        // travels without a FEN and starts from the normal initial setup.
        if (normalized is null) return null;
        if (!chessRules.IsValidFen(normalized)) throw new DomainException("challenge.handicap_fen_invalid", "The initial Handicap FEN is invalid.");
        return normalized;
    }
    private static string EffectiveStatus(GameChallenge challenge, DateTimeOffset now) => challenge.Status == GameChallengeStatus.Pending && challenge.ExpiresAtUtc <= now ? GameChallengeStatus.Expired.ToString() : challenge.Status.ToString();
    private static string ValidateTimeControl(string? value) { _ = ParseInitialTime(value); return value!.Trim(); }
    private static long ParseInitialTime(string? timeControl)
    {
        var parts = (timeControl ?? string.Empty).Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out var minutes) || !int.TryParse(parts[1], out var incrementSeconds) || minutes is < 1 or > 180 || incrementSeconds is < 0 or > 180) throw new DomainException("game.invalid_time_control", "Time control must use minutes+increment within the supported range.");
        return checked(minutes * 60_000L);
    }
}
