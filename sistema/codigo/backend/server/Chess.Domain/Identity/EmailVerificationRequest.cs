using Chess.Domain.Common;
namespace Chess.Domain.Identity;
public sealed class EmailVerificationRequest
{
    private EmailVerificationRequest() { }
    private EmailVerificationRequest(Guid userId, string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset now) { Id = Guid.NewGuid(); UserId = userId; TokenHash = tokenHash; ExpiresAtUtc = expiresAtUtc; CreatedAtUtc = now; }
    public Guid Id { get; private set; } public Guid UserId { get; private set; } public string TokenHash { get; private set; } = string.Empty; public DateTimeOffset ExpiresAtUtc { get; private set; } public DateTimeOffset? UsedAtUtc { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; } public byte[] RowVersion { get; private set; } = [];
    public static EmailVerificationRequest Create(Guid userId, string tokenHash, DateTimeOffset expiresAtUtc, DateTimeOffset now) => userId == Guid.Empty || string.IsNullOrWhiteSpace(tokenHash) || expiresAtUtc <= now ? throw new DomainException("identity.invalid_email_verification", "The email verification request is invalid.") : new(userId, tokenHash, expiresAtUtc, now);
    public bool IsUsable(DateTimeOffset now) => UsedAtUtc is null && ExpiresAtUtc > now;
    public void Use(DateTimeOffset now) { if (!IsUsable(now)) throw new DomainException("identity.invalid_email_verification", "The email verification link is invalid or expired."); UsedAtUtc = now; }
    public void Invalidate(DateTimeOffset now) { if (UsedAtUtc is null) UsedAtUtc = now; }
}
