using Chess.Domain.Common;

namespace Chess.Domain.Identity;

// Symmetric friendship edge stored in legacy-compatible directional columns.
// Services must treat either orientation as the same relationship.
public sealed class UserFriend
{
    private UserFriend() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public Guid FriendUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static UserFriend Create(Guid userId, Guid friendUserId, DateTimeOffset now)
    {
        if (userId == Guid.Empty || friendUserId == Guid.Empty || userId == friendUserId)
            throw new DomainException("social.invalid_friend", "A different active user is required.");
        return new UserFriend { UserId = userId, FriendUserId = friendUserId, CreatedAtUtc = now };
    }
}

/// <summary>
/// Pending invitation. A friendship edge is created only after the recipient accepts it.
/// Pair keys make the pending invitation unique regardless of its direction.
/// </summary>
public sealed class UserFriendRequest
{
    private UserFriendRequest() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid RequesterUserId { get; private set; }
    public Guid RecipientUserId { get; private set; }
    public Guid PairFirstUserId { get; private set; }
    public Guid PairSecondUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static UserFriendRequest Create(Guid requesterUserId, Guid recipientUserId, DateTimeOffset now)
    {
        if (requesterUserId == Guid.Empty || recipientUserId == Guid.Empty || requesterUserId == recipientUserId)
            throw new DomainException("social.invalid_friend", "A different active user is required.");

        var first = requesterUserId.CompareTo(recipientUserId) < 0 ? requesterUserId : recipientUserId;
        var second = first == requesterUserId ? recipientUserId : requesterUserId;
        return new UserFriendRequest
        {
            RequesterUserId = requesterUserId,
            RecipientUserId = recipientUserId,
            PairFirstUserId = first,
            PairSecondUserId = second,
            CreatedAtUtc = now
        };
    }
}

/// <summary>Directional safety boundary for direct-game invitations.</summary>
public sealed class UserChallengeBlock
{
    private UserChallengeBlock() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserId { get; private set; }
    public Guid BlockedUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static UserChallengeBlock Create(Guid userId, Guid blockedUserId, DateTimeOffset now)
    {
        if (userId == Guid.Empty || blockedUserId == Guid.Empty || userId == blockedUserId)
            throw new DomainException("challenge.invalid_block", "A different player is required.");
        return new UserChallengeBlock { UserId = userId, BlockedUserId = blockedUserId, CreatedAtUtc = now };
    }
}
