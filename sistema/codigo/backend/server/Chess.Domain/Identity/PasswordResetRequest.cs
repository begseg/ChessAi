using Chess.Domain.Common;

namespace Chess.Domain.Identity;

public sealed class PasswordResetRequest
{
    private PasswordResetRequest() { }

    private PasswordResetRequest(Guid id, Guid userId, string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset createdAtUtc)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public DateTimeOffset? UsedAtUtc { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static PasswordResetRequest Create(Guid userId, string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset now)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(tokenHash) || expiresAtUtc <= now)
            throw new DomainException("identity.invalid_password_reset", "The password reset request is invalid.");
        return new PasswordResetRequest(Guid.NewGuid(), userId, tokenHash, expiresAtUtc, now);
    }

    public bool IsUsable(DateTimeOffset now) => UsedAtUtc is null && ExpiresAtUtc > now;

    public void Use(DateTimeOffset now)
    {
        if (!IsUsable(now)) throw new DomainException("identity.invalid_password_reset", "The password reset link is invalid or expired.");
        UsedAtUtc = now;
    }

    public void Invalidate(DateTimeOffset now)
    {
        if (UsedAtUtc is null) UsedAtUtc = now;
    }
}
