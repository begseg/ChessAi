namespace Chess.Contracts.V1;

public sealed record RegisterRequest(string Email, string DisplayName, string Password, string UserName, bool TermsAccepted);

public sealed record LoginRequest(string Email, string Password);

public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public sealed record RequestPasswordResetRequest(string Email);

public sealed record ResetPasswordRequest(string Token, string NewPassword);
public sealed record ConfirmEmailRequest(string Token);
public sealed record ResendEmailVerificationRequest(string Email);

public sealed record AccountSessionDto(Guid FamilyId, DateTimeOffset CreatedAtUtc, DateTimeOffset ExpiresAtUtc, string? UserAgent, string? IpAddress);

public sealed record UpdateProfileRequest(
    string DisplayName,
    string? FirstName = null,
    string? LastName = null,
    Guid? CountryId = null,
    string? DocumentType = null,
    string? DocumentNumber = null,
    string? PhoneNumber = null);
public sealed record RequestEmailChangeRequest(string NewEmail, string CurrentPassword);

public sealed record UpdateUserPreferencesRequest(string BoardOrientation, bool ReducedMotion, Guid? BoardThemeId = null, Guid? BoardBorderThemeId = null, Guid? PieceCollectionId = null, Guid? PieceVariantId = null, decimal? PieceSize = null, string? BoardCoordinates = null, bool? AutoQueenPromotion = null, bool? ShowOpponentConfiguration = null);

public sealed record UserPreferencesDto(string BoardOrientation, bool ReducedMotion, Guid? BoardThemeId = null, Guid? BoardBorderThemeId = null, Guid? PieceCollectionId = null, Guid? PieceVariantId = null, decimal PieceSize = 1m, string BoardCoordinates = "Outer", bool AutoQueenPromotion = false, bool ShowOpponentConfiguration = true);

public sealed record AddFriendRequest(Guid UserId);

public sealed record FriendRequestDto(Guid Id, Guid RequesterUserId, string RequesterName, string? RequesterAvatarUrl, Guid RecipientUserId, string RecipientName, string? RecipientAvatarUrl, DateTimeOffset CreatedAtUtc, bool IsIncoming);

public sealed record FriendDto(Guid UserId, string DisplayName, string? AvatarUrl, int Rating, DateTimeOffset AddedAtUtc, bool IsOnline);

public sealed record FriendCandidateDto(Guid UserId, string DisplayName, string? AvatarUrl);
public sealed record FriendCandidatePageDto(IReadOnlyCollection<FriendCandidateDto> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public sealed record UserSessionDto(Guid UserId, string Email, string DisplayName, IReadOnlyCollection<string> Roles, string? AvatarUrl = null, string? UserName = null);

public sealed record AuthResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, UserSessionDto User);

public sealed record RefreshResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAtUtc, UserSessionDto User);
