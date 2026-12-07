using Chess.Domain.Identity;

namespace Chess.Application.Abstractions;

public interface IIdentityStore
{
    Task<UserAccount?> FindUserByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<UserAccount?> FindUserByUserNameAsync(string normalizedUserName, CancellationToken cancellationToken);

    Task<UserAccount?> FindUserByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<UserAccount>> ListActiveUsersAsync(Guid excludingUserId, string? search, CancellationToken cancellationToken);
    Task<bool> IsChallengeBlockedAsync(Guid userId, Guid otherUserId, CancellationToken cancellationToken);
    Task AddChallengeBlockAsync(UserChallengeBlock block, CancellationToken cancellationToken);
    Task<bool> RemoveChallengeBlockAsync(Guid userId, Guid blockedUserId, CancellationToken cancellationToken);

    Task<UserPreference?> FindPreferencesAsync(Guid userId, CancellationToken cancellationToken);

    Task AddPreferencesAsync(UserPreference preferences, CancellationToken cancellationToken);

    Task<bool> HasActiveAppearanceSelectionAsync(Guid? boardThemeId, Guid? boardBorderThemeId, Guid? pieceCollectionId, Guid? pieceVariantId, CancellationToken cancellationToken);

    Task<RefreshSession?> FindRefreshSessionAsync(string tokenHash, CancellationToken cancellationToken);

    Task<PasswordResetRequest?> FindPasswordResetRequestAsync(string tokenHash, CancellationToken cancellationToken);
    Task<EmailVerificationRequest?> FindEmailVerificationRequestAsync(string tokenHash, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<RefreshSession>> ListActiveRefreshSessionsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    Task AddUserAsync(UserAccount user, CancellationToken cancellationToken);

    Task AddRefreshSessionAsync(RefreshSession session, CancellationToken cancellationToken);

    Task AddPasswordResetRequestAsync(PasswordResetRequest request, CancellationToken cancellationToken);
    Task AddEmailVerificationRequestAsync(EmailVerificationRequest request, CancellationToken cancellationToken);
    Task RevokeEmailVerificationRequestsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    Task RevokePasswordResetRequestsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<bool> TryCompletePasswordResetAsync(UserAccount user, PasswordResetRequest reset, string newPasswordHash, DateTimeOffset now, CancellationToken cancellationToken);

    Task RevokeRefreshFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken cancellationToken);

    Task RevokeRefreshSessionsForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    Task<bool> RevokeRefreshFamilyForUserAsync(Guid userId, Guid familyId, DateTimeOffset now, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
