using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using System.Security.Cryptography;
using System.Text;

namespace Chess.Application.Identity;

public sealed class AuthenticationService(
    IIdentityStore identityStore,
    IPasswordService passwordService,
    ITokenService tokenService,
    IClock clock,
    ITransactionalEmailSender transactionalEmailSender,
    INotificationConnectionRevoker notificationConnections,
    IClassroomConnectionRevoker classroomConnections,
    IGameConnectionRevoker gameConnections,
    IBattleRushConnectionRevoker battleRushConnections)
{
    private const string CurrentTermsVersion = "chessface-2026-11";

    public async Task<AuthResult> RegisterAsync(
        RegisterRequest request,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        if (!request.TermsAccepted)
            throw new DomainException("identity.terms_required", "Terms of service and privacy policy must be accepted.");
        ValidatePassword(request.Password);
        var normalizedEmail = request.Email.Trim().ToUpperInvariant();
        if (await identityStore.FindUserByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            throw new DomainException("identity.email_in_use", "The email address is already registered.");
        }

        var normalizedUserName = request.UserName.Trim().ToUpperInvariant();
        if (await identityStore.FindUserByUserNameAsync(normalizedUserName, cancellationToken) is not null)
            throw new DomainException("identity.user_name_in_use", "The user name is already registered.");

        var now = clock.UtcNow;
        var user = UserAccount.Create(request.Email, request.DisplayName, now, request.UserName);
        user.AcceptTerms(CurrentTermsVersion, now);
        user.SetPasswordHash(passwordService.Hash(user, request.Password), now);
        await identityStore.AddUserAsync(user, cancellationToken);
        var result = await IssueSessionAsync(user, Guid.NewGuid(), userAgent, ipAddress, cancellationToken);
        await SendEmailVerificationAsync(user, cancellationToken);
        return result;
    }

    public async Task<AuthResult> LoginAsync(
        LoginRequest request,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByEmailAsync(request.Email.Trim().ToUpperInvariant(), cancellationToken);
        if (user is null || !user.IsActive || !passwordService.Verify(user, user.PasswordHash, request.Password))
        {
            throw new DomainException("identity.invalid_credentials", "Email or password is invalid.");
        }

        user.RecordLogin(clock.UtcNow);
        return await IssueSessionAsync(user, Guid.NewGuid(), userAgent, ipAddress, cancellationToken);
    }

    public async Task<AuthResult> LoginWithGoogleAsync(string email, string displayName, bool termsAccepted, string? userAgent, string? ipAddress, CancellationToken cancellationToken)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        var user = await identityStore.FindUserByEmailAsync(normalizedEmail, cancellationToken);
        var now = clock.UtcNow;
        if (user is null)
        {
            var baseName = new string(email.TakeWhile(character => character != '@').Where(character => char.IsLetterOrDigit(character) || character is '-' or '_' or '.').ToArray());
            if (baseName.Length < 3) baseName = "jugador";
            baseName = baseName[..Math.Min(24, baseName.Length)];
            var userName = $"{baseName}-{Guid.NewGuid():N}"[..Math.Min(32, baseName.Length + 33)];
            user = UserAccount.Create(email, string.IsNullOrWhiteSpace(displayName) ? baseName : displayName, now, userName);
            // ChessRegister presents Google before the local checkbox.  The
            // provider-verified registration is therefore allowed to create
            // the account; when the person explicitly accepted the local
            // terms we still persist that version and timestamp.
            if (termsAccepted) user.AcceptTerms(CurrentTermsVersion, now);
            user.SetPasswordHash(passwordService.Hash(user, Convert.ToHexString(RandomNumberGenerator.GetBytes(32))), now);
            user.ConfirmEmail(now);
            await identityStore.AddUserAsync(user, cancellationToken);
        }
        else if (!user.IsActive) throw new DomainException("identity.invalid_credentials", "Email or password is invalid.");

        user.RecordLogin(now);
        return await IssueSessionAsync(user, Guid.NewGuid(), userAgent, ipAddress, cancellationToken);
    }

    public async Task<AuthResult> RefreshAsync(
        string rawRefreshToken,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var tokenHash = tokenService.HashRefreshToken(rawRefreshToken);
        var existing = await identityStore.FindRefreshSessionAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            throw new DomainException("identity.invalid_refresh", "Refresh session is invalid.");
        }

        if (!existing.IsUsable(now))
        {
            await identityStore.RevokeRefreshFamilyAsync(existing.FamilyId, now, cancellationToken);
            throw new DomainException("identity.refresh_reuse", "Refresh session is no longer usable.");
        }

        var user = await identityStore.FindUserByIdAsync(existing.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new DomainException("identity.invalid_refresh", "Refresh session is invalid.");
        }

        var replacement = await CreateRefreshSessionAsync(user, existing.FamilyId, userAgent, ipAddress, cancellationToken);
        existing.Revoke(now, replacement.Session.Id);
        await identityStore.SaveChangesAsync(cancellationToken);
        return BuildResult(user, replacement.RawToken, replacement.Session.ExpiresAtUtc);
    }

    public async Task LogoutAsync(string? rawRefreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return;
        }

        var existing = await identityStore.FindRefreshSessionAsync(tokenService.HashRefreshToken(rawRefreshToken), cancellationToken);
        if (existing is null)
        {
            return;
        }

        await identityStore.RevokeRefreshFamilyAsync(existing.FamilyId, clock.UtcNow, cancellationToken);
    }

    public async Task ChangePasswordAsync(Guid userId, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken)
            ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");

        if (!user.IsActive || !passwordService.Verify(user, user.PasswordHash, request.CurrentPassword))
        {
            throw new DomainException("identity.invalid_current_password", "The current password is invalid.");
        }

        ValidatePassword(request.NewPassword);
        var now = clock.UtcNow;
        user.SetPasswordHash(passwordService.Hash(user, request.NewPassword), now);
        await identityStore.RevokeRefreshSessionsForUserAsync(user.Id, now, cancellationToken);
        await identityStore.SaveChangesAsync(cancellationToken);
        await RevokePrivateRealtimeAccessAsync(user.Id, cancellationToken);
    }

    public async Task RequestPasswordResetAsync(RequestPasswordResetRequest request, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByEmailAsync(request.Email.Trim().ToUpperInvariant(), cancellationToken);
        if (user is null || !user.IsActive) return;
        var now = clock.UtcNow;
        await identityStore.RevokePasswordResetRequestsForUserAsync(user.Id, now, cancellationToken);
        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        await identityStore.AddPasswordResetRequestAsync(PasswordResetRequest.Create(user.Id, HashResetToken(rawToken), now.AddMinutes(30), now), cancellationToken);
        await identityStore.SaveChangesAsync(cancellationToken);
        await transactionalEmailSender.SendPasswordResetAsync(user.Email, rawToken, cancellationToken);
    }

    public async Task ConfirmEmailAsync(string token, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;
        var request = await identityStore.FindEmailVerificationRequestAsync(HashResetToken(token), cancellationToken) ?? throw new DomainException("identity.invalid_email_verification", "The email confirmation link is invalid or expired.");
        if (!request.IsUsable(now)) throw new DomainException("identity.invalid_email_verification", "The email confirmation link is invalid or expired.");
        var user = await identityStore.FindUserByIdAsync(request.UserId, cancellationToken) ?? throw new DomainException("identity.invalid_email_verification", "The email confirmation link is invalid or expired.");
        request.Use(now); user.ConfirmEmail(now); await identityStore.SaveChangesAsync(cancellationToken);
    }
    public async Task ResendEmailVerificationAsync(string email, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByEmailAsync(email.Trim().ToUpperInvariant(), cancellationToken);
        if (user is null || !user.IsActive || user.IsEmailConfirmed) return;
        await SendEmailVerificationAsync(user, cancellationToken);
    }
    private Task SendEmailVerificationAsync(UserAccount user, CancellationToken cancellationToken) => SendEmailVerificationAsync(user, user.Email, cancellationToken);
    private async Task SendEmailVerificationAsync(UserAccount user, string recipientEmail, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow; await identityStore.RevokeEmailVerificationRequestsForUserAsync(user.Id, now, cancellationToken);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)); await identityStore.AddEmailVerificationRequestAsync(EmailVerificationRequest.Create(user.Id, HashResetToken(token), now.AddMinutes(30), now), cancellationToken); await identityStore.SaveChangesAsync(cancellationToken);
        await transactionalEmailSender.SendEmailVerificationAsync(recipientEmail, token, cancellationToken);
    }


    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        ValidatePassword(request.NewPassword);
        var now = clock.UtcNow;
        var reset = await identityStore.FindPasswordResetRequestAsync(HashResetToken(request.Token), cancellationToken)
            ?? throw new DomainException("identity.invalid_password_reset", "The password reset link is invalid or expired.");
        if (!reset.IsUsable(now)) throw new DomainException("identity.invalid_password_reset", "The password reset link is invalid or expired.");
        var user = await identityStore.FindUserByIdAsync(reset.UserId, cancellationToken);
        if (user is null || !user.IsActive) throw new DomainException("identity.invalid_password_reset", "The password reset link is invalid or expired.");
        var completed = await identityStore.TryCompletePasswordResetAsync(user, reset, passwordService.Hash(user, request.NewPassword), now, cancellationToken);
        if (!completed) throw new DomainException("identity.invalid_password_reset", "The password reset link is invalid or expired.");
        await RevokePrivateRealtimeAccessAsync(user.Id, cancellationToken);
    }

    public async Task<IReadOnlyCollection<AccountSessionDto>> ListAccountSessionsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken) ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");
        if (!user.IsActive) throw new DomainException("identity.invalid_session", "The current session is invalid.");
        var active = await identityStore.ListActiveRefreshSessionsForUserAsync(userId, clock.UtcNow, cancellationToken);
        return active.GroupBy(item => item.FamilyId).Select(group => group.OrderByDescending(item => item.CreatedAtUtc).First()).OrderByDescending(item => item.CreatedAtUtc)
            .Select(item => new AccountSessionDto(item.FamilyId, item.CreatedAtUtc, item.ExpiresAtUtc, item.UserAgent, item.IpAddress)).ToArray();
    }

    public async Task RevokeAccountSessionAsync(Guid userId, Guid familyId, CancellationToken cancellationToken)
    {
        if (familyId == Guid.Empty) throw new DomainException("identity.invalid_session", "The account session is invalid.");
        var revoked = await identityStore.RevokeRefreshFamilyForUserAsync(userId, familyId, clock.UtcNow, cancellationToken);
        if (!revoked) throw new DomainException("identity.session_not_found", "The account session was not found or is no longer active.");
    }

    public async Task<UserSessionDto> UpdateProfileAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken) ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");
        if (!user.IsActive) throw new DomainException("identity.invalid_session", "The current session is invalid.");
        var updatesOnlyDisplayName = request.FirstName is null
            && request.LastName is null
            && request.CountryId is null
            && request.DocumentType is null
            && request.DocumentNumber is null
            && request.PhoneNumber is null;
        if (updatesOnlyDisplayName)
            user.UpdateProfile(request.DisplayName, clock.UtcNow);
        else
            user.UpdateProfile(request.DisplayName, request.FirstName, request.LastName, request.CountryId, request.DocumentType, request.DocumentNumber, request.PhoneNumber, clock.UtcNow);
        await identityStore.SaveChangesAsync(cancellationToken);
        return new UserSessionDto(user.Id, user.Email, user.DisplayName, RoleNames(user), user.PublicAvatarUrl, user.UserName);
    }
    public async Task RequestEmailChangeAsync(Guid userId, RequestEmailChangeRequest request, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken) ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");
        if (!user.IsActive || !passwordService.Verify(user, user.PasswordHash, request.CurrentPassword)) throw new DomainException("identity.invalid_current_password", "The current password is invalid.");
        var existing = await identityStore.FindUserByEmailAsync(request.NewEmail.Trim().ToUpperInvariant(), cancellationToken);
        if (existing is not null && existing.Id != user.Id) throw new DomainException("identity.email_in_use", "The email address is already registered.");
        user.BeginEmailChange(request.NewEmail, clock.UtcNow);
        await SendEmailVerificationAsync(user, user.PendingEmail!, cancellationToken);
    }

    public async Task<UserSessionDto> UpdateAvatarAsync(Guid userId, string avatarPath, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken) ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");
        if (!user.IsActive) throw new DomainException("identity.invalid_session", "The current session is invalid.");
        user.SetManagedAvatar(avatarPath, clock.UtcNow);
        await identityStore.SaveChangesAsync(cancellationToken);
        return new UserSessionDto(user.Id, user.Email, user.DisplayName, RoleNames(user), user.PublicAvatarUrl, user.UserName);
    }

    public async Task<UserSessionDto> RemoveAvatarAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken) ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");
        if (!user.IsActive) throw new DomainException("identity.invalid_session", "The current session is invalid.");

        user.SetManagedAvatar(null, clock.UtcNow);
        await identityStore.SaveChangesAsync(cancellationToken);
        return new UserSessionDto(user.Id, user.Email, user.DisplayName, RoleNames(user), null, user.UserName);
    }

    public async Task<UserPreferencesDto> GetPreferencesAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken) ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");
        if (!user.IsActive) throw new DomainException("identity.invalid_session", "The current session is invalid.");
        var preferences = await identityStore.FindPreferencesAsync(userId, cancellationToken) ?? UserPreference.Create(userId, clock.UtcNow);
        return MapPreferences(preferences);
    }

    public async Task<UserPreferencesDto> UpdatePreferencesAsync(Guid userId, UpdateUserPreferencesRequest request, CancellationToken cancellationToken)
    {
        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken) ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");
        if (!user.IsActive || !Enum.TryParse<BoardOrientationPreference>(request.BoardOrientation, true, out var orientation) || (!string.IsNullOrWhiteSpace(request.BoardCoordinates) && !Enum.TryParse<BoardCoordinatePreference>(request.BoardCoordinates, true, out _))) throw new DomainException("identity.invalid_preferences", "The supplied preferences are invalid.");
        if (!await identityStore.HasActiveAppearanceSelectionAsync(request.BoardThemeId, request.BoardBorderThemeId, request.PieceCollectionId, request.PieceVariantId, cancellationToken))
            throw new DomainException("identity.invalid_preferences", "The supplied preferences are invalid.");
        var preferences = await identityStore.FindPreferencesAsync(userId, cancellationToken);
        if (preferences is null) { preferences = UserPreference.Create(userId, clock.UtcNow); await identityStore.AddPreferencesAsync(preferences, cancellationToken); }
        preferences.Update(orientation, request.ReducedMotion, clock.UtcNow);
        preferences.UpdateAppearance(request.BoardThemeId, request.BoardBorderThemeId, request.PieceCollectionId, request.PieceVariantId, request.PieceSize ?? preferences.PieceSize, string.IsNullOrWhiteSpace(request.BoardCoordinates) ? preferences.BoardCoordinates : Enum.Parse<BoardCoordinatePreference>(request.BoardCoordinates, true), request.AutoQueenPromotion ?? preferences.AutoQueenPromotion, request.ShowOpponentConfiguration ?? preferences.ShowOpponentConfiguration, clock.UtcNow);
        await identityStore.SaveChangesAsync(cancellationToken);
        return MapPreferences(preferences);
    }

    private static UserPreferencesDto MapPreferences(UserPreference preferences) => new(preferences.BoardOrientation.ToString(), preferences.ReducedMotion, preferences.BoardThemeId, preferences.BoardBorderThemeId, preferences.PieceCollectionId, preferences.PieceVariantId, preferences.PieceSize, preferences.BoardCoordinates.ToString(), preferences.AutoQueenPromotion, preferences.ShowOpponentConfiguration);

    private async Task<AuthResult> IssueSessionAsync(
        UserAccount user,
        Guid familyId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var created = await CreateRefreshSessionAsync(user, familyId, userAgent, ipAddress, cancellationToken);
        await identityStore.SaveChangesAsync(cancellationToken);
        return BuildResult(user, created.RawToken, created.Session.ExpiresAtUtc);
    }

    private async Task<(RefreshSession Session, string RawToken)> CreateRefreshSessionAsync(
        UserAccount user,
        Guid familyId,
        string? userAgent,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        var rawToken = tokenService.CreateRefreshToken();
        var now = clock.UtcNow;
        var session = RefreshSession.Create(
            user.Id,
            familyId,
            tokenService.HashRefreshToken(rawToken),
            now.Add(tokenService.RefreshLifetime),
            now,
            userAgent,
            ipAddress);
        await identityStore.AddRefreshSessionAsync(session, cancellationToken);
        return (session, rawToken);
    }

    private AuthResult BuildResult(UserAccount user, string refreshToken, DateTimeOffset refreshExpiresAtUtc)
    {
        var accessToken = tokenService.CreateAccessToken(user);
        var roles = RoleNames(user);
        var response = new AuthResponse(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            new UserSessionDto(user.Id, user.Email, user.DisplayName, roles, user.PublicAvatarUrl, user.UserName));
        return new AuthResult(response, refreshToken, refreshExpiresAtUtc);
    }

    private Task RevokePrivateRealtimeAccessAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.WhenAll(
            notificationConnections.RevokeUserNotificationAccessAsync(userId, cancellationToken),
            classroomConnections.RevokeUserClassroomAccessAsync(userId, cancellationToken),
            gameConnections.RevokeUserGameAccessAsync(userId, cancellationToken),
            battleRushConnections.RevokeUserBattleRushAccessAsync(userId, cancellationToken));

    private static string[] RoleNames(UserAccount user) => user.Roles
        .Select(item => SystemRoleCompatibility.CanonicalName(item.Role))
        .Distinct(StringComparer.Ordinal)
        .OrderBy(item => item, StringComparer.Ordinal)
        .ToArray();

    private static void ValidatePassword(string password)
    {
        if (!PasswordPolicy.IsSatisfiedBy(password))
        {
            throw new DomainException(
                "identity.weak_password",
                "Password must contain at least 3 characters, one uppercase letter, three numbers and two symbols.");
        }
    }

    private static string HashResetToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));
}
