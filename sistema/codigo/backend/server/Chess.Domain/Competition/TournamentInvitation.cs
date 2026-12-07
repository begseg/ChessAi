using Chess.Domain.Common;

namespace Chess.Domain.Competition;

public sealed class TournamentInvitation
{
    private TournamentInvitation() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid TournamentId { get; private set; }
    public string CodeHash { get; private set; } = string.Empty;
    public Guid CreatedByUserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public Guid? RedeemedByUserId { get; private set; }
    public DateTimeOffset? RedeemedAtUtc { get; private set; }
    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public static TournamentInvitation Create(Guid tournamentId, string codeHash, Guid actorUserId, DateTimeOffset createdAtUtc, DateTimeOffset expiresAtUtc)
    {
        if (expiresAtUtc <= createdAtUtc) throw new DomainException("tournament.invitation_invalid_expiry", "The invitation expiry must be in the future.");
        return new TournamentInvitation { TournamentId = tournamentId, CodeHash = Required(codeHash), CreatedByUserId = actorUserId, CreatedAtUtc = createdAtUtc, ExpiresAtUtc = expiresAtUtc };
    }

    public bool GrantsAccess(Guid userId) => RedeemedByUserId == userId && RevokedAtUtc is null;
    public void Redeem(Guid userId, DateTimeOffset now)
    {
        if (RevokedAtUtc is not null || ExpiresAtUtc <= now) throw new DomainException("tournament.invitation_expired", "The tournament invitation is no longer valid.");
        if (RedeemedByUserId is Guid current && current != userId) throw new DomainException("tournament.invitation_used", "The tournament invitation has already been used.");
        RedeemedByUserId = userId;
        RedeemedAtUtc ??= now;
    }
    public void Revoke(DateTimeOffset now) { RevokedAtUtc ??= now; }
    private static string Required(string value) => string.IsNullOrWhiteSpace(value) ? throw new DomainException("tournament.invitation_invalid", "The invitation code is required.") : value.Trim();
}
