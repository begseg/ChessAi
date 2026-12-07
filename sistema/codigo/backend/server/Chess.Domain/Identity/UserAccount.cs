using Chess.Domain.Common;

namespace Chess.Domain.Identity;

public sealed class UserAccount
{
    private readonly List<UserRoleAssignment> _roles = [];

    private UserAccount()
    {
    }

    private UserAccount(Guid id, string email, string displayName, DateTimeOffset createdAtUtc, string? userName)
    {
        Id = id;
        Email = NormalizeEmail(email);
        NormalizedEmail = Email.ToUpperInvariant();
        DisplayName = NormalizeDisplayName(displayName);
        UserName = NormalizeUserName(userName, id);
        NormalizedUserName = UserName.ToUpperInvariant();
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = createdAtUtc;
        IsActive = true;
    }

    public Guid Id { get; private set; }

    public string Email { get; private set; } = string.Empty;

    public string NormalizedEmail { get; private set; } = string.Empty;
    public string? PendingEmail { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public Guid? CountryId { get; private set; }

    public string? DocumentType { get; private set; }

    public string? DocumentNumber { get; private set; }

    public string? PhoneNumber { get; private set; }

    public string UserName { get; private set; } = string.Empty;

    public string NormalizedUserName { get; private set; } = string.Empty;

    public DateTimeOffset? TermsAcceptedAtUtc { get; private set; }
    public DateTimeOffset? EmailConfirmedAtUtc { get; private set; }
    public bool IsEmailConfirmed => EmailConfirmedAtUtc is not null;

    public string? TermsVersion { get; private set; }

    public string PasswordHash { get; private set; } = string.Empty;

    public string? AvatarUrl { get; private set; }

    public long SessionVersion { get; private set; }

    public bool IsActive { get; private set; }
    public string? DeactivationReason { get; private set; }
    public DateTimeOffset? DeactivatedAtUtc { get; private set; }
    public DateTimeOffset? ReactivateAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset UpdatedAtUtc { get; private set; }

    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public IReadOnlyCollection<UserRoleAssignment> Roles => _roles.AsReadOnly();

    public static UserAccount Create(string email, string displayName, DateTimeOffset now, string? userName = null)
    {
        var user = new UserAccount(Guid.NewGuid(), email, displayName, now, userName);
        user.AddRole(SystemRole.Player, now);
        user.AddRole(SystemRole.General, now);
        return user;
    }

    public void AcceptTerms(string version, DateTimeOffset acceptedAtUtc)
    {
        var normalizedVersion = version.Trim();
        if (normalizedVersion.Length is < 1 or > 80)
            throw new DomainException("identity.invalid_terms_version", "Terms version is invalid.");
        TermsVersion = normalizedVersion;
        TermsAcceptedAtUtc = acceptedAtUtc;
        UpdatedAtUtc = acceptedAtUtc;
    }
    public void ConfirmEmail(DateTimeOffset now) { if (!string.IsNullOrWhiteSpace(PendingEmail)) { Email = NormalizeEmail(PendingEmail); NormalizedEmail = Email.ToUpperInvariant(); PendingEmail = null; } EmailConfirmedAtUtc ??= now; UpdatedAtUtc = now; }
    public void BeginEmailChange(string email, DateTimeOffset now) { PendingEmail = NormalizeEmail(email); UpdatedAtUtc = now; }

    public void SetPasswordHash(string passwordHash, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("identity.password_hash_required", "Password hash is required.");
        }

        PasswordHash = passwordHash;
        SessionVersion++;
        UpdatedAtUtc = now;
    }

    public void AddRole(SystemRole role, DateTimeOffset now)
    {
        if (_roles.All(item => item.Role != role))
        {
            _roles.Add(UserRoleAssignment.Create(Id, role, now));
            UpdatedAtUtc = now;
        }
    }

    public void RemoveRole(SystemRole role, DateTimeOffset now)
    {
        var assignment = _roles.SingleOrDefault(item => item.Role == role);
        if (assignment is not null) { _roles.Remove(assignment); UpdatedAtUtc = now; }
    }

    public string? PublicAvatarUrl => !string.IsNullOrWhiteSpace(AvatarUrl) && IsManagedAvatarPath(AvatarUrl) ? AvatarUrl : null;

    public void UpdateProfile(
        string displayName,
        string? firstName,
        string? lastName,
        Guid? countryId,
        string? documentType,
        string? documentNumber,
        string? phoneNumber,
        DateTimeOffset now)
    {
        DisplayName = NormalizeDisplayName(displayName);
        FirstName = NormalizeRequiredName(firstName, "identity.invalid_first_name", "First name must contain only letters and be between 2 and 80 characters.");
        LastName = NormalizeRequiredName(lastName, "identity.invalid_last_name", "Last name must contain only letters and be between 2 and 80 characters.");
        if (countryId is null || countryId == Guid.Empty) throw new DomainException("identity.country_required", "Country is required.");
        CountryId = countryId;
        DocumentType = NormalizeDocumentType(documentType);
        if (DocumentType is null) throw new DomainException("identity.document_type_required", "Document type is required.");
        DocumentNumber = NormalizeRequiredDocumentNumber(documentNumber, DocumentType);
        PhoneNumber = NormalizeRequiredDigits(phoneNumber, 7, 15, "identity.invalid_phone_number", "Phone number must contain between 7 and 15 digits.");
        UpdatedAtUtc = now;
    }

    public void UpdateProfile(string displayName, DateTimeOffset now)
    {
        DisplayName = NormalizeDisplayName(displayName);
        UpdatedAtUtc = now;
    }

    public void SetManagedAvatar(string? avatarUrl, DateTimeOffset now)
    {
        var normalizedAvatar = avatarUrl?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedAvatar) && (normalizedAvatar.Length > 500 || !IsManagedAvatarPath(normalizedAvatar)))
            throw new DomainException("identity.invalid_avatar_url", "Avatar must use the managed local-media path.");
        AvatarUrl = string.IsNullOrWhiteSpace(normalizedAvatar) ? null : normalizedAvatar;
        UpdatedAtUtc = now;
    }

    private bool IsManagedAvatarPath(string value)
    {
        var prefix = $"/uploads/avatars/{Id:N}/";
        if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return false;
        var fileName = value[prefix.Length..];
        if (fileName is "avatar.png" or "avatar.jpg" or "avatar.webp") return true;
        var extension = Path.GetExtension(fileName);
        if (extension is not ".png" and not ".jpg" and not ".webp" || !fileName.StartsWith("avatar-", StringComparison.OrdinalIgnoreCase)) return false;
        return Guid.TryParseExact(fileName["avatar-".Length..^extension.Length], "N", out _);
    }

    public void RecordLogin(DateTimeOffset now)
    {
        LastLoginAtUtc = now;
        UpdatedAtUtc = now;
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        if (isActive) ReactivateAtUtc = null;
        UpdatedAtUtc = now;
    }

    public void Deactivate(string reason, DateTimeOffset? reactivateAtUtc, DateTimeOffset now)
    {
        var normalized = reason?.Trim() ?? string.Empty;
        if (normalized.Length is < 3 or > 500) throw new DomainException("identity.deactivation_reason_required", "A deactivation reason must contain between 3 and 500 characters.");
        if (reactivateAtUtc is not null && reactivateAtUtc <= now) throw new DomainException("identity.invalid_reactivation_time", "Reactivation time must be in the future.");
        IsActive = false; DeactivationReason = normalized; DeactivatedAtUtc = now; ReactivateAtUtc = reactivateAtUtc; UpdatedAtUtc = now;
    }

    public void InvalidateSessions(DateTimeOffset now)
    {
        SessionVersion++;
        UpdatedAtUtc = now;
    }

    private static string NormalizeEmail(string email)
    {
        var normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length is < 5 or > 254 || !normalized.Contains('@', StringComparison.Ordinal))
        {
            throw new DomainException("identity.invalid_email", "A valid email address is required.");
        }

        return normalized;
    }

    private static string NormalizeDisplayName(string displayName)
    {
        var normalized = displayName.Trim();
        if (normalized.Length is < 2 or > 80)
        {
            throw new DomainException("identity.invalid_display_name", "Display name must contain between 2 and 80 characters.");
        }

        return normalized;
    }

    private static string NormalizeOptional(string? value, int maximumLength, string code, string message)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length > maximumLength) throw new DomainException(code, message);
        return normalized;
    }

    private static string NormalizeRequiredName(string? value, string code, string message)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length is < 2 or > 80
            || normalized.Any(character => !(char.IsLetter(character) || char.IsWhiteSpace(character) || character is '-' or '\'')))
            throw new DomainException(code, message);
        return normalized;
    }

    private static string? NormalizeDocumentType(string? value)
    {
        var normalized = (value ?? string.Empty).Trim().ToUpperInvariant();
        if (normalized.Length == 0) return null;
        if (normalized is not ("DNI" or "CE")) throw new DomainException("identity.invalid_document_type", "Document type must be DNI or CE.");
        return normalized;
    }

    private static string? NormalizeDigits(string? value, int maximumLength, string code, string message)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length == 0) return null;
        if (normalized.Length > maximumLength || normalized.Any(character => !char.IsDigit(character))) throw new DomainException(code, message);
        return normalized;
    }

    private static string NormalizeRequiredDigits(string? value, int minimumLength, int maximumLength, string code, string message)
    {
        var normalized = (value ?? string.Empty).Trim();
        if (normalized.Length < minimumLength || normalized.Length > maximumLength || normalized.Any(character => !char.IsDigit(character)))
            throw new DomainException(code, message);
        return normalized;
    }

    private static string NormalizeRequiredDocumentNumber(string? value, string documentType)
    {
        var normalized = (value ?? string.Empty).Trim();
        var validLength = documentType == "DNI" ? normalized.Length == 8 : normalized.Length is >= 9 and <= 13;
        if (!validLength || normalized.Any(character => !char.IsDigit(character)))
            throw new DomainException("identity.invalid_document_number", documentType == "DNI" ? "DNI must contain exactly 8 digits." : "Foreign resident card must contain between 9 and 13 digits.");
        return normalized;
    }

    private static string NormalizeUserName(string? userName, Guid id)
    {
        var normalized = string.IsNullOrWhiteSpace(userName) ? id.ToString("N") : userName.Trim();
        if (normalized.Length is < 3 or > 32 || normalized.Any(character => !(char.IsLetterOrDigit(character) || character is '-' or '_' or '.')))
            throw new DomainException("identity.invalid_user_name", "User name must contain 3 to 32 letters, numbers, dots, hyphens or underscores.");
        return normalized;
    }
}
