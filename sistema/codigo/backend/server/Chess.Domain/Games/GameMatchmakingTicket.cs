using Chess.Domain.Common;

namespace Chess.Domain.Games;

public enum GameMatchmakingTicketStatus { Queued, Matched, Cancelled, Expired }

/// <summary>Represents one player's short-lived request for an automatic opponent.</summary>
public sealed class GameMatchmakingTicket
{
    private GameMatchmakingTicket() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public string TimeControl { get; private set; } = string.Empty;
    public string Variant { get; private set; } = GameVariants.Standard;
    public int? MinimumRating { get; private set; }
    public int? MaximumRating { get; private set; }
    public GameMatchmakingTicketStatus Status { get; private set; }
    public Guid? GameId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static GameMatchmakingTicket Create(Guid userId, string timeControl, string variant, DateTimeOffset now, DateTimeOffset expiresAtUtc, int? minimumRating = null, int? maximumRating = null)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(timeControl) || expiresAtUtc <= now)
            throw new DomainException("matchmaking.invalid", "The matchmaking request is invalid.");
        if (minimumRating is < 0 or > 4000 || maximumRating is < 0 or > 4000 || minimumRating > maximumRating)
            throw new DomainException("matchmaking.invalid_rating_range", "The matchmaking rating range is invalid.");

        return new GameMatchmakingTicket
        {
            UserId = userId,
            TimeControl = timeControl.Trim(), Variant = GameVariants.NormalizeSupported(variant), MinimumRating = minimumRating, MaximumRating = maximumRating,
            Status = GameMatchmakingTicketStatus.Queued,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc
        };
    }

    public static GameMatchmakingTicket Create(Guid userId, string timeControl, DateTimeOffset now, DateTimeOffset expiresAtUtc) =>
        Create(userId, timeControl, GameVariants.Standard, now, expiresAtUtc);

    public bool IsQueuedAt(DateTimeOffset now) => Status == GameMatchmakingTicketStatus.Queued && ExpiresAtUtc > now;

    public void Match(Guid gameId, DateTimeOffset now)
    {
        EnsureQueued(now);
        if (gameId == Guid.Empty) throw new DomainException("matchmaking.invalid", "A matched game is required.");
        Status = GameMatchmakingTicketStatus.Matched;
        GameId = gameId;
        ResolvedAtUtc = now;
    }

    public void Cancel(Guid actorUserId, DateTimeOffset now)
    {
        if (actorUserId != UserId) throw new DomainException("matchmaking.access_denied", "Only the queued player can cancel this request.");
        if (Status == GameMatchmakingTicketStatus.Cancelled) return;
        EnsureQueued(now);
        Status = GameMatchmakingTicketStatus.Cancelled;
        ResolvedAtUtc = now;
    }

    public void Expire(DateTimeOffset now)
    {
        if (Status == GameMatchmakingTicketStatus.Queued && ExpiresAtUtc <= now)
        {
            Status = GameMatchmakingTicketStatus.Expired;
            ResolvedAtUtc = now;
        }
    }

    private void EnsureQueued(DateTimeOffset now)
    {
        Expire(now);
        if (Status != GameMatchmakingTicketStatus.Queued)
            throw new DomainException("matchmaking.not_queued", "This matchmaking request is no longer queued.");
    }
}
