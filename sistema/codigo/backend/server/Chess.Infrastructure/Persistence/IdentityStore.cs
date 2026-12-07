using Chess.Application.Abstractions;
using Chess.Domain.Backoffice;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class IdentityStore(ChessDbContext dbContext) : IIdentityStore
{
    public Task<UserAccount?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        dbContext.Users.Include(item => item.Roles)
            .SingleOrDefaultAsync(item => item.NormalizedEmail == normalizedEmail, cancellationToken);

    public Task<UserAccount?> FindUserByUserNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        dbContext.Users.Include(item => item.Roles)
            .SingleOrDefaultAsync(item => item.NormalizedUserName == normalizedUserName, cancellationToken);

    public Task<UserAccount?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.Include(item => item.Roles)
            .SingleOrDefaultAsync(item => item.Id == userId, cancellationToken);

    public async Task<IReadOnlyCollection<UserAccount>> ListActiveUsersAsync(Guid excludingUserId, string? search, CancellationToken cancellationToken)
    {
        var query = dbContext.Users.AsNoTracking().Where(item => item.IsActive && item.Id != excludingUserId
            && !dbContext.UserChallengeBlocks.Any(block => (block.UserId == excludingUserId && block.BlockedUserId == item.Id) || (block.UserId == item.Id && block.BlockedUserId == excludingUserId)));
        var normalized = search?.Trim();
        if (!string.IsNullOrWhiteSpace(normalized))
        {
            var normalizedUserName = normalized.ToUpperInvariant();
            query = query.Where(item => item.DisplayName.Contains(normalized) || item.NormalizedUserName.Contains(normalizedUserName));
        }
        return await query.OrderBy(item => item.DisplayName).Take(20).ToArrayAsync(cancellationToken);
    }

    public Task<bool> IsChallengeBlockedAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken) =>
        dbContext.UserChallengeBlocks.AsNoTracking().AnyAsync(block => (block.UserId == userId && block.BlockedUserId == otherUserId) || (block.UserId == otherUserId && block.BlockedUserId == userId), cancellationToken);

    public Task AddChallengeBlockAsync(UserChallengeBlock block, CancellationToken cancellationToken) => dbContext.UserChallengeBlocks.AddAsync(block, cancellationToken).AsTask();

    public async Task<bool> RemoveChallengeBlockAsync(Guid userId, Guid blockedUserId, CancellationToken cancellationToken)
    {
        var block = await dbContext.UserChallengeBlocks.SingleOrDefaultAsync(item => item.UserId == userId && item.BlockedUserId == blockedUserId, cancellationToken);
        if (block is null) return false;
        dbContext.UserChallengeBlocks.Remove(block);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<UserPreference?> FindPreferencesAsync(Guid userId, CancellationToken cancellationToken) => dbContext.UserPreferences.SingleOrDefaultAsync(item => item.UserId == userId, cancellationToken);

    public Task AddPreferencesAsync(UserPreference preferences, CancellationToken cancellationToken) => dbContext.UserPreferences.AddAsync(preferences, cancellationToken).AsTask();

    public async Task<bool> HasActiveAppearanceSelectionAsync(Guid? boardThemeId, Guid? boardBorderThemeId, Guid? pieceCollectionId, Guid? pieceVariantId, CancellationToken cancellationToken)
    {
        if (boardThemeId.HasValue && !await dbContext.BoardThemes.AnyAsync(item => item.Id == boardThemeId && item.Status == PublicationStatus.Active, cancellationToken)) return false;
        if (boardBorderThemeId.HasValue && !await dbContext.BoardBorderThemes.AnyAsync(item => item.Id == boardBorderThemeId && item.Status == PublicationStatus.Active, cancellationToken)) return false;
        if (pieceCollectionId.HasValue && !await dbContext.PieceCollections.AnyAsync(item => item.Id == pieceCollectionId && item.Status == PublicationStatus.Active, cancellationToken)) return false;
        if (pieceVariantId.HasValue && (!pieceCollectionId.HasValue || !await dbContext.PieceVariants.AnyAsync(item => item.Id == pieceVariantId && item.PieceCollectionId == pieceCollectionId && item.Status == PublicationStatus.Active, cancellationToken))) return false;
        return true;
    }

    public Task<RefreshSession?> FindRefreshSessionAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.RefreshSessions.SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

    public Task<PasswordResetRequest?> FindPasswordResetRequestAsync(string tokenHash, CancellationToken cancellationToken) =>
        dbContext.PasswordResetRequests.SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);
    public Task<EmailVerificationRequest?> FindEmailVerificationRequestAsync(string tokenHash, CancellationToken cancellationToken) => dbContext.EmailVerificationRequests.SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyCollection<RefreshSession>> ListActiveRefreshSessionsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await dbContext.RefreshSessions.AsNoTracking().Where(item => item.UserId == userId && item.RevokedAtUtc == null && item.ExpiresAtUtc > now).OrderByDescending(item => item.CreatedAtUtc).ToArrayAsync(cancellationToken);

    public Task AddUserAsync(UserAccount user, CancellationToken cancellationToken) =>
        dbContext.Users.AddAsync(user, cancellationToken).AsTask();

    public Task AddRefreshSessionAsync(RefreshSession session, CancellationToken cancellationToken) =>
        dbContext.RefreshSessions.AddAsync(session, cancellationToken).AsTask();

    public Task AddPasswordResetRequestAsync(PasswordResetRequest request, CancellationToken cancellationToken) =>
        dbContext.PasswordResetRequests.AddAsync(request, cancellationToken).AsTask();
    public Task AddEmailVerificationRequestAsync(EmailVerificationRequest request, CancellationToken cancellationToken) => dbContext.EmailVerificationRequests.AddAsync(request, cancellationToken).AsTask();
    public Task RevokeEmailVerificationRequestsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken) => dbContext.EmailVerificationRequests.Where(item => item.UserId == userId && item.UsedAtUtc == null).ExecuteUpdateAsync(update => update.SetProperty(item => item.UsedAtUtc, now), cancellationToken);

    public async Task RevokePasswordResetRequestsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await dbContext.PasswordResetRequests.Where(item => item.UserId == userId && item.UsedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.UsedAtUtc, now), cancellationToken);
    }

    public async Task<bool> TryCompletePasswordResetAsync(UserAccount user, PasswordResetRequest reset, string newPasswordHash, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            reset.Use(now);
            user.SetPasswordHash(newPasswordHash, now);
            await RevokeRefreshSessionsForUserAsync(user.Id, now, cancellationToken);
            await dbContext.PasswordResetRequests.Where(item => item.UserId == user.Id && item.Id != reset.Id && item.UsedAtUtc == null)
                .ExecuteUpdateAsync(update => update.SetProperty(item => item.UsedAtUtc, now), cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task RevokeRefreshFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await dbContext.RefreshSessions
            .Where(item => item.FamilyId == familyId && item.RevokedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAtUtc, now), cancellationToken);
    }

    public async Task RevokeRefreshSessionsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await dbContext.RefreshSessions
            .Where(item => item.UserId == userId && item.RevokedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAtUtc, now), cancellationToken);
    }

    public async Task<bool> RevokeRefreshFamilyForUserAsync(Guid userId, Guid familyId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var changed = await dbContext.RefreshSessions
            .Where(item => item.UserId == userId && item.FamilyId == familyId && item.RevokedAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(item => item.RevokedAtUtc, now), cancellationToken);
        return changed > 0;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
