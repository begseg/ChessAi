using Chess.Application.Abstractions;
using Chess.Domain.Backoffice;
using Chess.Domain.Identity;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Chess.Api.IntegrationTests;

internal sealed class TestingIdentityStore(ChessDbContext db) : IIdentityStore
{
    private static readonly UserAccount ActiveUser = UserAccount.Create("policy-test@local.test", "Policy Test", DateTimeOffset.UtcNow);

    public Task<UserAccount?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) => db.Users.Include(item => item.Roles).SingleOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail, cancellationToken);
    public Task<UserAccount?> FindUserByUserNameAsync(string normalizedUserName, CancellationToken cancellationToken) => db.Users.Include(item => item.Roles).SingleOrDefaultAsync(item => item.NormalizedUserName == normalizedUserName, cancellationToken);
    public async Task<UserAccount?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) => await db.Users.Include(item => item.Roles).SingleOrDefaultAsync(item => item.Id == userId, cancellationToken) ?? ActiveUser;
    public async Task<IReadOnlyCollection<UserAccount>> ListActiveUsersAsync(Guid excludingUserId, string? search, CancellationToken cancellationToken)
    {
        var query = db.Users.AsNoTracking().Where(item => item.IsActive && item.Id != excludingUserId);
        var normalized = search?.Trim();
        if (!string.IsNullOrWhiteSpace(normalized))
        {
            var normalizedUserName = normalized.ToUpperInvariant();
            query = query.Where(item => item.DisplayName.Contains(normalized) || item.NormalizedUserName.Contains(normalizedUserName));
        }
        return await query.OrderBy(item => item.DisplayName).Take(20).ToArrayAsync(cancellationToken);
    }
    public Task<bool> IsChallengeBlockedAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken) => Task.FromResult(false);
    public Task AddChallengeBlockAsync(UserChallengeBlock block, CancellationToken cancellationToken) => Task.CompletedTask;
    public Task<bool> RemoveChallengeBlockAsync(Guid userId, Guid blockedUserId, CancellationToken cancellationToken) => Task.FromResult(false);
    // Unlike the policy fallback user, preferences are account-owned durable state.  The
    // integration host must exercise the same per-user persistence semantics as production.
    public Task<UserPreference?> FindPreferencesAsync(Guid userId, CancellationToken cancellationToken) => db.UserPreferences.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);
    public Task AddPreferencesAsync(UserPreference preferences, CancellationToken cancellationToken) => db.UserPreferences.AddAsync(preferences, cancellationToken).AsTask();

    public async Task<bool> HasActiveAppearanceSelectionAsync(Guid? boardThemeId, Guid? boardBorderThemeId, Guid? pieceCollectionId, Guid? pieceVariantId, CancellationToken cancellationToken)
    {
        if (boardThemeId.HasValue && !await db.BoardThemes.AnyAsync(item => item.Id == boardThemeId && item.Status == PublicationStatus.Active, cancellationToken)) return false;
        if (boardBorderThemeId.HasValue && !await db.BoardBorderThemes.AnyAsync(item => item.Id == boardBorderThemeId && item.Status == PublicationStatus.Active, cancellationToken)) return false;
        if (pieceCollectionId.HasValue && !await db.PieceCollections.AnyAsync(item => item.Id == pieceCollectionId && item.Status == PublicationStatus.Active, cancellationToken)) return false;
        if (pieceVariantId.HasValue && (!pieceCollectionId.HasValue || !await db.PieceVariants.AnyAsync(item => item.Id == pieceVariantId && item.PieceCollectionId == pieceCollectionId && item.Status == PublicationStatus.Active, cancellationToken))) return false;
        return true;
    }
    public Task<RefreshSession?> FindRefreshSessionAsync(string tokenHash, CancellationToken cancellationToken) => db.RefreshSessions.SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
    public Task<PasswordResetRequest?> FindPasswordResetRequestAsync(string tokenHash, CancellationToken cancellationToken) => db.PasswordResetRequests.SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
    public Task<EmailVerificationRequest?> FindEmailVerificationRequestAsync(string tokenHash, CancellationToken cancellationToken) => db.EmailVerificationRequests.SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
    public async Task<IReadOnlyCollection<RefreshSession>> ListActiveRefreshSessionsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) => await db.RefreshSessions.Where(item => item.UserId == userId && item.RevokedAtUtc == null && item.ExpiresAtUtc > now).ToArrayAsync(cancellationToken);
    public Task AddUserAsync(UserAccount user, CancellationToken cancellationToken) => db.Users.AddAsync(user, cancellationToken).AsTask();
    public Task AddRefreshSessionAsync(RefreshSession session, CancellationToken cancellationToken) => db.RefreshSessions.AddAsync(session, cancellationToken).AsTask();
    public Task AddPasswordResetRequestAsync(PasswordResetRequest request, CancellationToken cancellationToken) => db.PasswordResetRequests.AddAsync(request, cancellationToken).AsTask();
    public Task AddEmailVerificationRequestAsync(EmailVerificationRequest request, CancellationToken cancellationToken) => db.EmailVerificationRequests.AddAsync(request, cancellationToken).AsTask();
    public async Task RevokeEmailVerificationRequestsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) { foreach (var item in await db.EmailVerificationRequests.Where(item => item.UserId == userId && item.UsedAtUtc == null).ToListAsync(cancellationToken)) item.Invalidate(now); }
    public async Task RevokePasswordResetRequestsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) { foreach (var item in await db.PasswordResetRequests.Where(item => item.UserId == userId && item.UsedAtUtc == null).ToListAsync(cancellationToken)) item.Invalidate(now); }
    public async Task<bool> TryCompletePasswordResetAsync(UserAccount user, PasswordResetRequest reset, string newPasswordHash, DateTimeOffset now, CancellationToken cancellationToken) { if (!reset.IsUsable(now)) return false; reset.Use(now); user.SetPasswordHash(newPasswordHash, now); await RevokeRefreshSessionsForUserAsync(user.Id, now, cancellationToken); foreach (var item in await db.PasswordResetRequests.Where(item => item.UserId == user.Id && item.Id != reset.Id && item.UsedAtUtc == null).ToListAsync(cancellationToken)) item.Invalidate(now); await db.SaveChangesAsync(cancellationToken); return true; }
    public async Task RevokeRefreshFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken) { foreach (var item in await db.RefreshSessions.Where(item => item.FamilyId == familyId && item.RevokedAtUtc == null).ToListAsync(cancellationToken)) item.Revoke(now); }
    public async Task RevokeRefreshSessionsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) { foreach (var item in await db.RefreshSessions.Where(item => item.UserId == userId && item.RevokedAtUtc == null).ToListAsync(cancellationToken)) item.Revoke(now); }
    public async Task<bool> RevokeRefreshFamilyForUserAsync(Guid userId, Guid familyId, DateTimeOffset now, CancellationToken cancellationToken) { var sessions = await db.RefreshSessions.Where(item => item.UserId == userId && item.FamilyId == familyId && item.RevokedAtUtc == null).ToListAsync(cancellationToken); foreach (var item in sessions) item.Revoke(now); await db.SaveChangesAsync(cancellationToken); return sessions.Count > 0; }
    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
