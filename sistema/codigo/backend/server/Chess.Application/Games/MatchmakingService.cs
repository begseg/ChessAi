using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Games;

namespace Chess.Application.Games;

public sealed class MatchmakingService(IMatchmakingStore matchmakingStore, IIdentityStore identityStore, IGameStore gameStore, IClock clock, IGameConfigurationPolicy? gameConfigurationPolicy = null)
{
    public async Task<MatchmakingTicketDto> JoinAsync(Guid actorUserId, JoinMatchmakingRequest request, CancellationToken ct)
    {
        await RequireActiveUser(actorUserId, ct);
        var timeControl = ValidateTimeControl(request.TimeControl); var variant = GameVariants.NormalizeSupported(request.Variant);
        if (gameConfigurationPolicy is not null)
        {
            await gameConfigurationPolicy.EnsureActiveTimeControlAsync(timeControl, ct);
            await gameConfigurationPolicy.EnsureActiveVariantAsync(variant, ct);
        }
        if (GameVariants.AllowsCustomInitialFen(variant))
            throw new DomainException("matchmaking.handicap_requires_direct_challenge", "A custom-position game must be created as a direct challenge with its initial FEN.");
        if (request.MinimumRatingDelta is > 0 || request.MaximumRatingDelta is < 0)
            throw new DomainException("matchmaking.invalid_rating_range", "The Elo range must use a negative minimum and a positive maximum offset.");
        var result = await matchmakingStore.JoinOrMatchAsync(actorUserId, timeControl, variant, ParseInitialTime(timeControl), request.MinimumRatingDelta, request.MaximumRatingDelta, clock.UtcNow, ct);
        return Map(result.Ticket, clock.UtcNow);
    }

    public async Task<MatchmakingTicketDto?> MineAsync(Guid actorUserId, CancellationToken ct)
    {
        await RequireActiveUser(actorUserId, ct);
        var ticket = await matchmakingStore.FindLatestForUserAsync(actorUserId, ct);
        if (ticket is null) return null;
        var now = clock.UtcNow;
        ticket.Expire(now);
        await matchmakingStore.SaveChangesAsync(ct);
        if (ticket.Status == GameMatchmakingTicketStatus.Matched && ticket.GameId is Guid gameId)
        {
            var game = await gameStore.FindByIdAsync(gameId, ct);
            if (game is null || game.Status != GameStatus.Active) return null;
        }
        return Map(ticket, now);
    }

    public async Task<MatchmakingTicketDto> CancelAsync(Guid actorUserId, CancellationToken ct)
    {
        await RequireActiveUser(actorUserId, ct);
        var ticket = await matchmakingStore.FindLatestForUserAsync(actorUserId, ct)
            ?? throw new DomainException("matchmaking.not_found", "There is no matchmaking request to cancel.");
        var now = clock.UtcNow;
        ticket.Cancel(actorUserId, now);
        try
        {
            await matchmakingStore.SaveChangesAsync(ct);
        }
        catch (DomainException exception) when (exception.Code == "matchmaking.concurrent_update")
        {
            var durable = await matchmakingStore.FindLatestForUserAsync(actorUserId, ct);
            if (durable is null || durable.Status != GameMatchmakingTicketStatus.Cancelled) throw;
            return Map(durable, clock.UtcNow);
        }
        return Map(ticket, now);
    }

    private async Task RequireActiveUser(Guid userId, CancellationToken ct)
    {
        var user = await identityStore.FindUserByIdAsync(userId, ct);
        if (user is null || !user.IsActive)
            throw new DomainException("matchmaking.player_unavailable", "The player is not available for matchmaking.");
    }

    private static MatchmakingTicketDto Map(GameMatchmakingTicket ticket, DateTimeOffset now) => new(ticket.Id, ticket.TimeControl, ticket.Variant, EffectiveStatus(ticket, now), ticket.GameId, ticket.CreatedAtUtc, ticket.ExpiresAtUtc, ticket.ResolvedAtUtc, ticket.MinimumRating, ticket.MaximumRating);
    private static string EffectiveStatus(GameMatchmakingTicket ticket, DateTimeOffset now) => ticket.Status == GameMatchmakingTicketStatus.Queued && ticket.ExpiresAtUtc <= now ? GameMatchmakingTicketStatus.Expired.ToString() : ticket.Status.ToString();
    private static string ValidateTimeControl(string? value) { _ = ParseInitialTime(value); return value!.Trim(); }
    private static long ParseInitialTime(string? timeControl)
    {
        var parts = (timeControl ?? string.Empty).Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out var minutes) || !int.TryParse(parts[1], out var incrementSeconds) || minutes is < 1 or > 180 || incrementSeconds is < 0 or > 180)
            throw new DomainException("game.invalid_time_control", "Time control must use minutes+increment within the supported range.");
        return checked(minutes * 60_000L);
    }
}
