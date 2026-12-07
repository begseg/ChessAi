using Chess.Domain.Common;

namespace Chess.Domain.Games;

public enum GameChallengeStatus { Pending, Accepted, Declined, Cancelled, Expired }

public sealed class GameChallenge
{
    private GameChallenge() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ChallengerUserId { get; private set; }
    public Guid? OpponentUserId { get; private set; }
    public int? MinimumRating { get; private set; }
    public int? MaximumRating { get; private set; }
    public string TimeControl { get; private set; } = string.Empty;
    public string Variant { get; private set; } = GameVariants.Standard;
    /// <summary>Optional durable setup used exclusively by a Handicap challenge.</summary>
    public string? InitialFen { get; private set; }
    public GameChallengeStatus Status { get; private set; }
    public Guid? GameId { get; private set; }
    public Guid? RematchOfGameId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? RespondedAtUtc { get; private set; }
    public Guid? AdministrativelyCancelledByUserId { get; private set; }
    public string? AdministrativeCancellationReason { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static GameChallenge Create(Guid challengerUserId, Guid opponentUserId, string timeControl, string variant, DateTimeOffset now, DateTimeOffset expiresAtUtc, string? initialFen = null)
    {
        if (challengerUserId == Guid.Empty || opponentUserId == Guid.Empty || challengerUserId == opponentUserId || string.IsNullOrWhiteSpace(timeControl) || expiresAtUtc <= now)
            throw new DomainException("challenge.invalid", "The game challenge is invalid.");
        var normalizedVariant = GameVariants.NormalizeSupported(variant);
        var normalizedFen = string.IsNullOrWhiteSpace(initialFen) ? null : initialFen.Trim();
        if (!GameVariants.AllowsCustomInitialFen(normalizedVariant) && normalizedFen is not null)
            throw new DomainException("challenge.initial_fen_not_allowed", "Only Handicap challenges may define an initial FEN.");
        return new GameChallenge { ChallengerUserId = challengerUserId, OpponentUserId = opponentUserId, TimeControl = timeControl.Trim(), Variant = normalizedVariant, InitialFen = normalizedFen, Status = GameChallengeStatus.Pending, CreatedAtUtc = now, ExpiresAtUtc = expiresAtUtc };
    }

    public static GameChallenge CreateOpen(Guid challengerUserId, string timeControl, string variant, int? minimumRating, int? maximumRating, DateTimeOffset now, DateTimeOffset expiresAtUtc)
    {
        if (challengerUserId == Guid.Empty || string.IsNullOrWhiteSpace(timeControl) || expiresAtUtc <= now)
            throw new DomainException("challenge.invalid", "The game challenge is invalid.");
        if (minimumRating is < 0 or > 4000 || maximumRating is < 0 or > 4000 || (minimumRating is not null && maximumRating is not null && minimumRating > maximumRating))
            throw new DomainException("challenge.invalid_rating_range", "The challenge rating range is invalid.");
        return new GameChallenge
        {
            ChallengerUserId = challengerUserId,
            OpponentUserId = null,
            TimeControl = timeControl.Trim(),
            Variant = GameVariants.NormalizeSupported(variant),
            MinimumRating = minimumRating,
            MaximumRating = maximumRating,
            Status = GameChallengeStatus.Pending,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc
        };
    }

    public bool IsOpen => OpponentUserId is null;

    public static GameChallenge Create(Guid challengerUserId, Guid opponentUserId, string timeControl, DateTimeOffset now, DateTimeOffset expiresAtUtc) =>
        Create(challengerUserId, opponentUserId, timeControl, GameVariants.Standard, now, expiresAtUtc);

    public static GameChallenge CreateRematch(Guid challengerUserId, Guid opponentUserId, Guid originalGameId, string timeControl, string variant, DateTimeOffset now, DateTimeOffset expiresAtUtc, string? initialFen = null)
    {
        if (originalGameId == Guid.Empty) throw new DomainException("game.rematch_reference_required", "The finished game is required for a rematch request.");
        var challenge = Create(challengerUserId, opponentUserId, timeControl, variant, now, expiresAtUtc, initialFen);
        challenge.RematchOfGameId = originalGameId;
        return challenge;
    }

    public bool IsPendingAt(DateTimeOffset now) => Status == GameChallengeStatus.Pending && ExpiresAtUtc > now;

    public void Accept(Guid actorUserId, Guid gameId, DateTimeOffset now)
    {
        EnsurePending(now);
        if (IsOpen)
        {
            if (actorUserId == Guid.Empty || actorUserId == ChallengerUserId)
                throw new DomainException("challenge.access_denied", "The challenger cannot accept their own challenge.");
            OpponentUserId = actorUserId;
        }
        else EnsureOpponent(actorUserId);
        if (gameId == Guid.Empty) throw new DomainException("challenge.invalid", "The created game is required.");
        Status = GameChallengeStatus.Accepted;
        GameId = gameId;
        RespondedAtUtc = now;
    }

    public void Decline(Guid actorUserId, DateTimeOffset now)
    {
        if (IsOpen) throw new DomainException("challenge.open_cannot_decline", "An open challenge can only be played or cancelled.");
        EnsureOpponent(actorUserId);
        EnsurePending(now);
        Status = GameChallengeStatus.Declined;
        RespondedAtUtc = now;
    }

    public void Cancel(Guid actorUserId, DateTimeOffset now)
    {
        if (actorUserId != ChallengerUserId) throw new DomainException("challenge.access_denied", "Only the challenger can cancel this challenge.");
        if (Status == GameChallengeStatus.Cancelled) return;
        EnsurePending(now);
        Status = GameChallengeStatus.Cancelled;
        RespondedAtUtc = now;
    }

    public void CancelAdministratively(Guid administratorUserId, string? reason, DateTimeOffset now)
    {
        var normalizedReason = (reason ?? string.Empty).Trim();
        if (administratorUserId == Guid.Empty || normalizedReason.Length is < 3 or > 500)
            throw new DomainException("challenge.invalid_administrative_cancellation", "An administrator and a cancellation reason between 3 and 500 characters are required.");
        if (Status == GameChallengeStatus.Cancelled) return;
        EnsurePending(now);
        Status = GameChallengeStatus.Cancelled;
        RespondedAtUtc = now;
        AdministrativelyCancelledByUserId = administratorUserId;
        AdministrativeCancellationReason = normalizedReason;
    }

    // Kept only for compatibility with in-process legacy tests. HTTP administration
    // always supplies an actor and a reason through the overload above.
    public void CancelAdministratively(DateTimeOffset now)
    {
        if (Status == GameChallengeStatus.Cancelled) return;
        EnsurePending(now);
        Status = GameChallengeStatus.Cancelled;
        RespondedAtUtc = now;
    }

    public void Expire(DateTimeOffset now)
    {
        if (Status == GameChallengeStatus.Pending && ExpiresAtUtc <= now) { Status = GameChallengeStatus.Expired; RespondedAtUtc = now; }
    }

    private void EnsureOpponent(Guid actorUserId)
    {
        if (OpponentUserId is null || actorUserId != OpponentUserId.Value) throw new DomainException("challenge.access_denied", "Only the invited opponent can respond to this challenge.");
    }
    private void EnsurePending(DateTimeOffset now)
    {
        Expire(now);
        if (Status != GameChallengeStatus.Pending) throw new DomainException("challenge.not_pending", "This challenge is no longer pending.");
    }
}
