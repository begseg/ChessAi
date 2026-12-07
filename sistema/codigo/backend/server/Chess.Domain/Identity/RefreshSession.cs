namespace Chess.Domain.Identity;

public sealed class RefreshSession
{
    private RefreshSession()
    {
    }

    private RefreshSession(
        Guid id,
        Guid userId,
        Guid familyId,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset createdAtUtc,
        string? userAgent,
        string? ipAddress)
    {
        Id = id;
        UserId = userId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        ExpiresAtUtc = expiresAtUtc;
        CreatedAtUtc = createdAtUtc;
        UserAgent = userAgent;
        IpAddress = ipAddress;
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid FamilyId { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public Guid? ReplacedById { get; private set; }

    public string? UserAgent { get; private set; }

    public string? IpAddress { get; private set; }

    public bool IsUsable(DateTimeOffset now) => RevokedAtUtc is null && ExpiresAtUtc > now;

    public static RefreshSession Create(
        Guid userId,
        Guid familyId,
        string tokenHash,
        DateTimeOffset expiresAtUtc,
        DateTimeOffset now,
        string? userAgent,
        string? ipAddress) =>
        new(Guid.NewGuid(), userId, familyId, tokenHash, expiresAtUtc, now, userAgent, ipAddress);

    public void Revoke(DateTimeOffset now, Guid? replacedById = null)
    {
        RevokedAtUtc ??= now;
        ReplacedById = replacedById;
    }
}
