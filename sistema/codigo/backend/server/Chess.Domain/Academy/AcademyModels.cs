namespace Chess.Domain.Academy;

public enum EnrollmentStatus { Pending, Active, Suspended, Completed, Cancelled }
public enum PaymentStatus { Submitted, Approved, Rejected }
public enum OfferingStatus { Draft, Open, Closed, Cancelled }
public enum OfferingPaymentMode { OneTime, Subscription }
public enum OfferingClassroomMode { Scheduled, Free }
public enum PaymentFrequencyUnit { Days, Months }
public enum SubscriptionStatus { PendingProvider, PendingAuthorization, Active, Paused, Cancelled, Expired }
public enum ClassroomStatus { Scheduled, Open, Closed, Cancelled }

public sealed class ReferenceCountry
{
    private ReferenceCountry() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? FlagImagePath { get; private set; }
    /// <summary>Only exposes a local managed country-flag path; historical external paths remain audit-only.</summary>
    public string? PublicFlagImagePath => IsManagedFlagPath(FlagImagePath) ? FlagImagePath : null;
    public bool IsActive { get; private set; }
    public static ReferenceCountry Create(string code, string name, string? flagImagePath = null) => new() { Code = Backoffice.ManagedEntity.Required(code, 30), Name = Backoffice.ManagedEntity.Required(name, 150), FlagImagePath = string.IsNullOrWhiteSpace(flagImagePath) ? null : flagImagePath.Trim(), IsActive = true };
    public void Update(string name, string? flagImagePath)
    {
        Name = Backoffice.ManagedEntity.Required(name, 150);
        FlagImagePath = string.IsNullOrWhiteSpace(flagImagePath) ? null : flagImagePath.Trim();
    }
    public void SetActive(bool isActive) => IsActive = isActive;
    private bool IsManagedFlagPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || path.Length > 1000) return false;
        var prefix = $"/uploads/countries/{Id:D}/flag.";
        if (!path.StartsWith(prefix, StringComparison.Ordinal)) return false;
        var extension = path[prefix.Length..];
        return extension is "png" or "jpg" or "jpeg" or "webp";
    }
}

public sealed class Academy
{
    private Academy() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public Guid OwnerUserId { get; private set; }
    public Guid? CountryId { get; private set; }
    public string WebsiteUrl { get; private set; } = string.Empty;
    public string MobilePhone { get; private set; } = string.Empty;
    public string ContactEmail { get; private set; } = string.Empty;
    public string ContactPhone { get; private set; } = string.Empty;
    public string? LogoPath { get; private set; }
    public string? BannerPath { get; private set; }
    /// <summary>Safe public projection of the managed academy logo, if the persisted value is valid.</summary>
    public string? PublicLogoPath => ManagedMediaPath(LogoPath, "logo");
    /// <summary>Safe public projection of the managed academy banner, if the persisted value is valid.</summary>
    public string? PublicBannerPath => ManagedMediaPath(BannerPath, "banner");
    /// <summary>Safe projection of an academy site retained from durable historical data.</summary>
    public string? PublicWebsiteUrl => TryNormalizeWebsiteUrl(WebsiteUrl, out var normalized) ? normalized : null;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public long Revision { get; private set; } = 1;

    public static Academy Create(string code, string name, string? description, Guid owner, Guid? countryId, string? websiteUrl, string? mobilePhone, string? email, string? phone, DateTimeOffset now)
    {
        if (owner == Guid.Empty) throw new Common.DomainException("academy.owner_required", "Owner is required.");
        return new Academy { Code = Backoffice.ManagedEntity.Required(code, 80), Name = Backoffice.ManagedEntity.Required(name, 200), Description = (description ?? string.Empty).Trim(), OwnerUserId = owner, CountryId = countryId, WebsiteUrl = CleanUrl(websiteUrl), MobilePhone = LegacyDigits(mobilePhone, "academy.invalid_mobile"), ContactEmail = (email ?? string.Empty).Trim(), ContactPhone = Digits(phone, "academy.invalid_contact_phone"), IsActive = true, CreatedAtUtc = now, UpdatedAtUtc = now };
    }

    public void Update(string name, string? description, Guid? countryId, string? websiteUrl, string? mobilePhone, string? email, string? phone, DateTimeOffset now)
    {
        Name = Backoffice.ManagedEntity.Required(name, 200); Description = (description ?? string.Empty).Trim(); CountryId = countryId; WebsiteUrl = CleanUrl(websiteUrl); MobilePhone = LegacyDigits(mobilePhone, "academy.invalid_mobile"); ContactEmail = (email ?? string.Empty).Trim(); ContactPhone = Digits(phone, "academy.invalid_contact_phone"); UpdatedAtUtc = now; Revision++;
    }

    public void SetMedia(string? logoPath, string? bannerPath, DateTimeOffset now)
    {
        if (logoPath is not null && !IsManagedMediaPath(logoPath, "logo")) throw new Common.DomainException("academy.invalid_logo_path", "Invalid logo storage path.");
        if (bannerPath is not null && !IsManagedMediaPath(bannerPath, "banner")) throw new Common.DomainException("academy.invalid_banner_path", "Invalid banner storage path.");
        if (logoPath is not null) LogoPath = logoPath; if (bannerPath is not null) BannerPath = bannerPath; UpdatedAtUtc = now; Revision++;
    }

    public void ClearMedia(bool logo, DateTimeOffset now)
    {
        if (logo) LogoPath = null; else BannerPath = null;
        UpdatedAtUtc = now; Revision++;
    }

    public void SetActive(bool isActive, DateTimeOffset now)
    {
        IsActive = isActive;
        UpdatedAtUtc = now;
        Revision++;
    }

    private static string CleanUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        if (!TryNormalizeWebsiteUrl(value, out var normalized)) throw new Common.DomainException("academy.invalid_website", "Website must be a valid HTTP or HTTPS URL without embedded credentials.");
        return normalized!;
    }

    private static bool TryNormalizeWebsiteUrl(string? value, out string? normalized)
    {
        normalized = null;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var candidate = value.Trim();
        if (candidate.Length > 1000 || !Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || !string.IsNullOrEmpty(uri.UserInfo)) return false;
        normalized = uri.AbsoluteUri;
        return true;
    }

    private string? ManagedMediaPath(string? value, string kind) => IsManagedMediaPath(value, kind) ? value : null;

    private bool IsManagedMediaPath(string? value, string kind)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var prefix = $"/uploads/academies/{Id:N}/";
        if (!value.StartsWith(prefix, StringComparison.Ordinal)) return false;
        var fileName = value[prefix.Length..];
        if (fileName.Length == 0 || fileName.IndexOfAny(['/', '\\']) >= 0) return false;
        var extension = Path.GetExtension(fileName);
        if (extension is not ".png" and not ".jpg" and not ".jpeg" and not ".webp") return false;
        var stem = fileName[..^extension.Length];
        if (string.Equals(stem, kind, StringComparison.Ordinal)) return true;
        var generatedPrefix = kind + "-";
        return stem.StartsWith(generatedPrefix, StringComparison.Ordinal) && Guid.TryParseExact(stem[generatedPrefix.Length..], "N", out _);
    }
    private static string Digits(string? value, string code)
    {
        var clean = (value ?? string.Empty).Trim();
        if (clean.Length > 0 && clean.Any(x => !char.IsDigit(x) && x != '+' && x != '-' && x != ' ' && x != '(' && x != ')')) throw new Common.DomainException(code, "Phone number contains invalid characters.");
        return clean;
    }
    private static string LegacyDigits(string? value, string code)
    {
        var clean = (value ?? string.Empty).Trim();
        if (clean.Any(x => !char.IsDigit(x))) throw new Common.DomainException(code, "This legacy field only accepts digits.");
        return clean;
    }
}

public sealed class AcademyContact
{
    private AcademyContact() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AcademyId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string MobilePhone { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public bool IsPrimary { get; private set; }
    public static AcademyContact Create(Guid academyId, string? firstName, string? lastName, string? mobilePhone, string? email)
    {
        if (academyId == Guid.Empty) throw new Common.DomainException("academy_contact.academy_required", "Academy is required.");
        return new AcademyContact { AcademyId = academyId, FirstName = (firstName ?? string.Empty).Trim(), LastName = (lastName ?? string.Empty).Trim(), MobilePhone = (mobilePhone ?? string.Empty).Trim(), Email = (email ?? string.Empty).Trim(), IsPrimary = true };
    }
    public void Update(string? firstName, string? lastName, string? mobilePhone, string? email) { FirstName = (firstName ?? string.Empty).Trim(); LastName = (lastName ?? string.Empty).Trim(); MobilePhone = (mobilePhone ?? string.Empty).Trim(); Email = (email ?? string.Empty).Trim(); }
}

public sealed class AcademyPaymentProfile
{
    private AcademyPaymentProfile() { }
    public Guid AcademyId { get; private set; }
    public string AccountHolder { get; private set; } = string.Empty;
    public string AccountNumber { get; private set; } = string.Empty;
    public string InterbankCode { get; private set; } = string.Empty;
    public string BinanceWallet { get; private set; } = string.Empty;
    public static AcademyPaymentProfile Create(Guid academyId, string? accountHolder, string? accountNumber, string? interbankCode, string? binanceWallet) => new() { AcademyId = academyId, AccountHolder = (accountHolder ?? string.Empty).Trim(), AccountNumber = Numeric(accountNumber, "academy.invalid_account_number"), InterbankCode = Numeric(interbankCode, "academy.invalid_interbank_code"), BinanceWallet = Wallet(binanceWallet) };
    public void Update(string? accountHolder, string? accountNumber, string? interbankCode, string? binanceWallet) { AccountHolder = (accountHolder ?? string.Empty).Trim(); AccountNumber = Numeric(accountNumber, "academy.invalid_account_number"); InterbankCode = Numeric(interbankCode, "academy.invalid_interbank_code"); BinanceWallet = Wallet(binanceWallet); }
    private static string Numeric(string? value, string code) { var normalized = (value ?? string.Empty).Trim(); if (normalized.Any(x => !char.IsDigit(x))) throw new Common.DomainException(code, "This legacy field only accepts digits."); return normalized; }
    private static string Wallet(string? value) { var normalized = (value ?? string.Empty).Trim(); if (normalized.Length > 50) throw new Common.DomainException("academy.wallet_too_long", "Wallet Binance cannot exceed 50 characters."); return normalized; }
}

public sealed class AcademyCourse
{
    private AcademyCourse() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid AcademyId { get; private set; } public string Code { get; private set; } = string.Empty; public string Name { get; private set; } = string.Empty; public string Description { get; private set; } = string.Empty; public bool IsActive { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; }
    public static AcademyCourse Create(Guid academy, string code, string name, string? description, DateTimeOffset now) { if (academy == Guid.Empty) throw new Common.DomainException("course.academy_required", "Academy is required."); return new AcademyCourse { AcademyId = academy, Code = Backoffice.ManagedEntity.Required(code, 80), Name = Backoffice.ManagedEntity.Required(name, 200), Description = (description ?? string.Empty).Trim(), IsActive = true, CreatedAtUtc = now }; }
    public void Update(string code, string name, string? description) { Code = Backoffice.ManagedEntity.Required(code, 80); Name = Backoffice.ManagedEntity.Required(name, 200); Description = (description ?? string.Empty).Trim(); }
    public void SetActive(bool isActive) => IsActive = isActive;
}
public sealed class CourseModule
{
    private CourseModule() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CourseId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string CategoryName { get; private set; } = string.Empty;
    public string ActivityName { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsVisible { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static CourseModule CreateInitialBoard(Guid courseId, DateTimeOffset now)
    {
        if (courseId == Guid.Empty) throw new Common.DomainException("course_module.course_required", "Course is required.");
        return new CourseModule { CourseId = courseId, Name = "Tablero", CategoryName = "Tablero", ActivityName = "Tablero", SortOrder = 1, IsVisible = true, CreatedAtUtc = now };
    }
    public static CourseModule Create(Guid courseId, string name, int sortOrder, DateTimeOffset now) { if (courseId == Guid.Empty || string.IsNullOrWhiteSpace(name) || sortOrder < 1) throw new Common.DomainException("course_module.invalid", "Module is invalid."); return new CourseModule { CourseId = courseId, Name = name.Trim(), Description = string.Empty, CategoryName = string.Empty, ActivityName = string.Empty, SortOrder = sortOrder, IsVisible = true, CreatedAtUtc = now }; }
    public void Update(string name, int sortOrder, string? description = null) { var normalizedDescription = (description ?? string.Empty).Trim(); if (string.IsNullOrWhiteSpace(name) || normalizedDescription.Length > 2000 || sortOrder < 1) throw new Common.DomainException("course_module.invalid", "Module is invalid."); Name = name.Trim(); Description = normalizedDescription; SortOrder = sortOrder; }
    public void SetVisibility(bool isVisible) => IsVisible = isVisible;
}
public sealed class CourseCategory
{
    private CourseCategory() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ModuleId { get; private set; } public string Name { get; private set; } = string.Empty; public string Description { get; private set; } = string.Empty; public int SortOrder { get; private set; } public bool IsVisible { get; private set; }
    public static CourseCategory CreateInitialBoard(Guid moduleId) { if (moduleId == Guid.Empty) throw new Common.DomainException("course_category.module_required", "Module is required."); return new CourseCategory { ModuleId = moduleId, Name = "Tablero", Description = string.Empty, SortOrder = 1, IsVisible = true }; }
    public static CourseCategory Create(Guid moduleId, string name, string? description, int sortOrder)
    {
        var normalizedName = (name ?? string.Empty).Trim();
        var normalizedDescription = (description ?? string.Empty).Trim();
        if (moduleId == Guid.Empty || normalizedName.Length is 0 or > 200 || normalizedDescription.Length > 2000 || sortOrder < 1)
            throw new Common.DomainException("course_category.invalid", "Category is invalid.");
        return new CourseCategory { ModuleId = moduleId, Name = normalizedName, Description = normalizedDescription, SortOrder = sortOrder, IsVisible = true };
    }
    public void Update(string name, string? description, int sortOrder)
    {
        var updated = Create(ModuleId, name, description, sortOrder);
        Name = updated.Name;
        Description = updated.Description;
        SortOrder = updated.SortOrder;
    }
    public void SetVisibility(bool isVisible) => IsVisible = isVisible;
}
public static class CourseActivityTypes
{
    public const string Board = "board";
    public const string Video = "video";
    public const string Lesson = "lesson";
    public const string Test = "test";
    public const string Resource = "resource";
    public const string Homework = "homework";
    public const string Forum = "forum";

    private static readonly HashSet<string> Supported = new(StringComparer.OrdinalIgnoreCase)
    {
        Board, Video, Lesson, Test, Resource, Homework, Forum
    };

    public static string Normalize(string? value)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (!Supported.Contains(normalized))
            throw new Common.DomainException("course_activity.invalid_type", "Activity type is not supported.");
        return normalized.ToLowerInvariant();
    }

    public static string? NormalizeBoardPgn(string? value)
    {
        var normalized = value?.Trim();
        if (string.IsNullOrWhiteSpace(normalized)) return null;
        if (normalized.Length > 12000 || (!normalized.Contains("1.", StringComparison.Ordinal) && !normalized.Contains("[FEN ", StringComparison.OrdinalIgnoreCase)))
            throw new Common.DomainException("course_activity.invalid_board_pgn", "The board PGN is invalid.");
        return normalized;
    }
}

public sealed class CourseActivity
{
    private CourseActivity() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid CategoryId { get; private set; } public string Name { get; private set; } = string.Empty; public string Description { get; private set; } = string.Empty; public string ActivityType { get; private set; } = string.Empty; public int EstimatedMinutes { get; private set; } public int? MaximumQuestions { get; private set; } public int SortOrder { get; private set; } public bool IsVisible { get; private set; }
    public static CourseActivity CreateInitialBoard(Guid categoryId) { if (categoryId == Guid.Empty) throw new Common.DomainException("course_activity.category_required", "Category is required."); return new CourseActivity { CategoryId = categoryId, Name = "Tablero", Description = string.Empty, ActivityType = CourseActivityTypes.Board, EstimatedMinutes = 0, SortOrder = 1, IsVisible = true }; }
    public static CourseActivity Create(Guid categoryId, string name, string? description, string activityType, int minutes, int? maxQuestions, int sortOrder)
    {
        var normalizedName = name?.Trim() ?? string.Empty;
        var normalizedDescription = (description ?? string.Empty).Trim();
        if (categoryId == Guid.Empty || normalizedName.Length is 0 or > 200 || normalizedDescription.Length > 2000 || minutes < 0 || maxQuestions < 0 || sortOrder < 1)
            throw new Common.DomainException("course_activity.invalid", "Activity is invalid.");
        return new CourseActivity { CategoryId = categoryId, Name = normalizedName, Description = normalizedDescription, ActivityType = CourseActivityTypes.Normalize(activityType), EstimatedMinutes = minutes, MaximumQuestions = maxQuestions, SortOrder = sortOrder, IsVisible = true };
    }
    public void Update(string name, string? description, string activityType, int minutes, int? maxQuestions, int sortOrder) { var updated = Create(CategoryId, name, description, activityType, minutes, maxQuestions, sortOrder); Name = updated.Name; Description = updated.Description; ActivityType = updated.ActivityType; EstimatedMinutes = updated.EstimatedMinutes; MaximumQuestions = updated.MaximumQuestions; SortOrder = updated.SortOrder; }
    public void SetVisibility(bool isVisible) => IsVisible = isVisible;
}
public sealed class CourseSheet
{
    private CourseSheet() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ActivityId { get; private set; } public string Name { get; private set; } = string.Empty; public string Description { get; private set; } = string.Empty; public string? VideoUrl { get; private set; } public string? ImagePath { get; private set; } public string? Text1 { get; private set; } public string? Text2 { get; private set; } public string? Text3 { get; private set; } public string? AttachmentPath { get; private set; } public string? AttachmentFileName { get; private set; } public string? AttachmentContentType { get; private set; } public long? AttachmentSize { get; private set; } public string? DocumentPath { get; private set; } public int? QuestionType { get; private set; } public decimal Score { get; private set; } public int SortOrder { get; private set; }
    public static CourseSheet CreateInitialBoard(Guid activityId) { if (activityId == Guid.Empty) throw new Common.DomainException("course_sheet.activity_required", "Activity is required."); return new CourseSheet { ActivityId = activityId, Name = "Tablero", Description = string.Empty, QuestionType = CourseSheetQuestionTypes.SingleChoice, Score = 0, SortOrder = 1 }; }
    public static CourseSheet Create(Guid activityId, string name, string? description, string? text1, decimal score, int sortOrder, int questionType = CourseSheetQuestionTypes.SingleChoice)
    {
        var normalizedName = name?.Trim() ?? string.Empty;
        var normalizedDescription = (description ?? string.Empty).Trim();
        var normalizedText = text1?.Trim();
        if (activityId == Guid.Empty || normalizedName.Length is 0 or > 200 || normalizedDescription.Length > 2000 || normalizedText?.Length > 12000 || score < 0 || sortOrder < 1 || !CourseSheetQuestionTypes.IsSupported(questionType))
            throw new Common.DomainException("course_sheet.invalid", "Sheet is invalid.");
        return new CourseSheet { ActivityId = activityId, Name = normalizedName, Description = normalizedDescription, Text1 = normalizedText, QuestionType = questionType, Score = score, SortOrder = sortOrder };
    }
    public void Update(string name, string? description, string? text1, decimal score, int sortOrder, int questionType = CourseSheetQuestionTypes.SingleChoice) { var updated = Create(ActivityId, name, description, text1, score, sortOrder, questionType); Name = updated.Name; Description = updated.Description; Text1 = updated.Text1; QuestionType = updated.QuestionType; Score = updated.Score; SortOrder = updated.SortOrder; }
    public void SetSortOrder(int sortOrder) { if (sortOrder < 1) throw new Common.DomainException("course_sheet.invalid_order", "Sheet order is invalid."); SortOrder = sortOrder; }
    public void SetAttachment(string path, string fileName, string contentType, long size)
    {
        var normalizedPath = path?.Trim() ?? string.Empty;
        var normalizedName = fileName?.Trim() ?? string.Empty;
        var normalizedType = contentType?.Trim() ?? string.Empty;
        if (normalizedPath.Length is 0 or > 1000 || normalizedName.Length is 0 or > 180 || normalizedType.Length is 0 or > 100 || size is < 1 or > 10 * 1024 * 1024)
            throw new Common.DomainException("course_sheet.attachment_invalid", "The sheet attachment is invalid.");
        AttachmentPath = normalizedPath;
        AttachmentFileName = normalizedName;
        AttachmentContentType = normalizedType;
        AttachmentSize = size;
    }
}

public static class CourseSheetQuestionTypes
{
    public const int SingleChoice = 9;
    public const int MultipleChoice = 10;
    public static bool IsSupported(int value) => value is SingleChoice or MultipleChoice;
    public static string Code(int? value) => value == MultipleChoice ? "SeleccionMultiple" : "UnaOpcion";
    public static int Parse(string? value) => string.Equals(value?.Trim(), "SeleccionMultiple", StringComparison.OrdinalIgnoreCase) ? MultipleChoice : string.Equals(value?.Trim(), "UnaOpcion", StringComparison.OrdinalIgnoreCase) ? SingleChoice : throw new Common.DomainException("course_sheet.invalid_question_type", "Question type must match the legacy catalogue.");
}

public sealed class CourseSheetOption
{
    private CourseSheetOption() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CourseSheetId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsCorrect { get; private set; }
    public int SortOrder { get; private set; }
    public static CourseSheetOption Create(Guid courseSheetId, string name, string? description, bool isCorrect, int sortOrder)
    {
        var normalizedName = name?.Trim() ?? string.Empty;
        var normalizedDescription = (description ?? string.Empty).Trim();
        if (courseSheetId == Guid.Empty || normalizedName.Length is 0 or > 500 || normalizedDescription.Length > 2000 || sortOrder < 1) throw new Common.DomainException("course_sheet_option.invalid", "Sheet option is invalid.");
        return new CourseSheetOption { CourseSheetId = courseSheetId, Name = normalizedName, Description = normalizedDescription, IsCorrect = isCorrect, SortOrder = sortOrder };
    }
    public void Update(string name, string? description, bool isCorrect, int sortOrder) { var updated = Create(CourseSheetId, name, description, isCorrect, sortOrder); Name = updated.Name; Description = updated.Description; IsCorrect = updated.IsCorrect; SortOrder = updated.SortOrder; }
    public void SetSortOrder(int sortOrder) { if (sortOrder < 1) throw new Common.DomainException("course_sheet_option.invalid_order", "Option order is invalid."); SortOrder = sortOrder; }
}

public sealed class CourseSheetResult
{
    private CourseSheetResult() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CourseSheetId { get; private set; }
    public Guid EnrollmentId { get; private set; }
    public Guid StudentUserId { get; private set; }
    public decimal Score { get; private set; }
    public bool IsCorrect { get; private set; }
    public int ElapsedSeconds { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public static CourseSheetResult Create(Guid sheetId, Guid enrollmentId, Guid studentUserId, decimal score, bool isCorrect, int elapsedSeconds, DateTimeOffset submittedAtUtc)
    {
        if (sheetId == Guid.Empty || enrollmentId == Guid.Empty || studentUserId == Guid.Empty || score < 0 || elapsedSeconds < 0) throw new Common.DomainException("course_sheet_result.invalid", "Sheet result is invalid.");
        return new CourseSheetResult { CourseSheetId = sheetId, EnrollmentId = enrollmentId, StudentUserId = studentUserId, Score = score, IsCorrect = isCorrect, ElapsedSeconds = elapsedSeconds, SubmittedAtUtc = submittedAtUtc };
    }
}

public sealed class CourseSheetResponse
{
    private CourseSheetResponse() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CourseSheetResultId { get; private set; }
    public Guid CourseSheetOptionId { get; private set; }
    public static CourseSheetResponse Create(Guid resultId, Guid optionId) { if (resultId == Guid.Empty || optionId == Guid.Empty) throw new Common.DomainException("course_sheet_response.invalid", "Sheet response is invalid."); return new CourseSheetResponse { CourseSheetResultId = resultId, CourseSheetOptionId = optionId }; }
}

public enum CourseActivityAttemptStatus { Pending, InProgress, Finished }

/// <summary>
/// Durable per-enrollment evaluation lifecycle. This is the modern equivalent of legacy ALUActividad;
/// it deliberately belongs to an enrollment instead of CourseActivity so one group cannot start or
/// finish another group's student attempt.
/// </summary>
public sealed class CourseActivityAttempt
{
    private CourseActivityAttempt() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EnrollmentId { get; private set; }
    public Guid CourseActivityId { get; private set; }
    public CourseActivityAttemptStatus Status { get; private set; }
    public DateTimeOffset? StartedAtUtc { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public DateTimeOffset? FinishedAtUtc { get; private set; }
    public string QuestionSequence { get; private set; } = string.Empty;

    public static CourseActivityAttempt Start(Guid enrollmentId, Guid activityId, DateTimeOffset now, int durationMinutes, IReadOnlyCollection<Guid>? questionSequence = null)
    {
        if (enrollmentId == Guid.Empty || activityId == Guid.Empty || durationMinutes < 0)
            throw new Common.DomainException("course_activity_attempt.invalid", "Enrollment and evaluation are required.");
        var selectedQuestions = questionSequence?.ToArray() ?? [];
        if (selectedQuestions.Any(x => x == Guid.Empty) || selectedQuestions.Distinct().Count() != selectedQuestions.Length)
            throw new Common.DomainException("course_activity_attempt.invalid_sequence", "The evaluation question sequence is invalid.");
        return new CourseActivityAttempt
        {
            EnrollmentId = enrollmentId,
            CourseActivityId = activityId,
            Status = CourseActivityAttemptStatus.InProgress,
            StartedAtUtc = now,
            ExpiresAtUtc = durationMinutes > 0 ? now.AddMinutes(durationMinutes) : null,
            QuestionSequence = string.Join(',', selectedQuestions.Select(x => x.ToString("D")))
        };
    }

    public IReadOnlyList<Guid> SelectedQuestionIds() => string.IsNullOrWhiteSpace(QuestionSequence)
        ? []
        : QuestionSequence.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Guid.Parse).ToArray();

    public bool HasExpired(DateTimeOffset now) => Status == CourseActivityAttemptStatus.InProgress && ExpiresAtUtc is { } expiresAt && now >= expiresAt;

    public void Finish(DateTimeOffset now)
    {
        if (Status == CourseActivityAttemptStatus.Finished) return;
        if (Status != CourseActivityAttemptStatus.InProgress || StartedAtUtc is null)
            throw new Common.DomainException("learning.evaluation_not_started", "The evaluation has not been started.");
        if (now < StartedAtUtc.Value)
            throw new Common.DomainException("course_activity_attempt.invalid_finish", "The evaluation cannot finish before it starts.");
        Status = CourseActivityAttemptStatus.Finished;
        FinishedAtUtc = ExpiresAtUtc is { } expiresAt && now >= expiresAt ? expiresAt : now;
    }
}

public enum CourseHomeworkSubmissionStatus { Submitted, Reviewed }

/// <summary>One durable legacy-style ALUHoja file delivery per enrollment and homework sheet.</summary>
public sealed class CourseHomeworkSubmission
{
    private CourseHomeworkSubmission() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EnrollmentId { get; private set; }
    public Guid CourseSheetId { get; private set; }
    public string FileKey { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long FileSize { get; private set; }
    public CourseHomeworkSubmissionStatus Status { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public Guid? ReviewedByUserId { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public decimal? Score { get; private set; }
    public string? Feedback { get; private set; }

    public static CourseHomeworkSubmission Submit(Guid enrollmentId, Guid sheetId, string fileKey, string fileName, string contentType, long fileSize, DateTimeOffset now)
    {
        var key = fileKey?.Trim() ?? string.Empty;
        var name = fileName?.Trim() ?? string.Empty;
        var type = contentType?.Trim() ?? string.Empty;
        if (enrollmentId == Guid.Empty || sheetId == Guid.Empty || key.Length is 0 or > 260 || name.Length is 0 or > 180 || type.Length is 0 or > 100 || fileSize is < 1 or > 10 * 1024 * 1024)
            throw new Common.DomainException("homework_submission.invalid", "The homework submission is invalid.");
        return new CourseHomeworkSubmission { EnrollmentId = enrollmentId, CourseSheetId = sheetId, FileKey = key, FileName = name, ContentType = type, FileSize = fileSize, Status = CourseHomeworkSubmissionStatus.Submitted, SubmittedAtUtc = now };
    }

    public void Review(Guid reviewerUserId, decimal? score, string? feedback, DateTimeOffset now)
    {
        var normalizedFeedback = feedback?.Trim();
        if (reviewerUserId == Guid.Empty || score is < 0 || normalizedFeedback?.Length > 4000 || now < SubmittedAtUtc)
            throw new Common.DomainException("homework_submission.review_invalid", "The homework review is invalid.");
        Status = CourseHomeworkSubmissionStatus.Reviewed;
        ReviewedByUserId = reviewerUserId;
        ReviewedAtUtc = now;
        Score = score;
        Feedback = string.IsNullOrEmpty(normalizedFeedback) ? null : normalizedFeedback;
    }
}
public sealed class LearningContentProgress
{
    private LearningContentProgress() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid StudentUserId { get; private set; }
    public Guid CourseSheetId { get; private set; }
    public DateTimeOffset CompletedAtUtc { get; private set; }

    public static LearningContentProgress Complete(Guid studentUserId, Guid courseSheetId, DateTimeOffset completedAtUtc)
    {
        if (studentUserId == Guid.Empty || courseSheetId == Guid.Empty) throw new Common.DomainException("learning_content_progress.reference_required", "Student and course sheet are required.");
        return new LearningContentProgress { StudentUserId = studentUserId, CourseSheetId = courseSheetId, CompletedAtUtc = completedAtUtc };
    }
}
public sealed class CourseOffering
{
    private CourseOffering() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid AcademyId { get; private set; } public Guid CourseId { get; private set; } public Guid TeacherUserId { get; private set; } public string Name { get; private set; } = string.Empty; public string Description { get; private set; } = string.Empty; public DateTimeOffset StartsAtUtc { get; private set; } public DateTimeOffset EndsAtUtc { get; private set; } public decimal Amount { get; private set; } public int SessionCount { get; private set; } public int Capacity { get; private set; } public string Schedule { get; private set; } = string.Empty; public string? MeetingLink { get; private set; } public OfferingStatus Status { get; private set; } public bool IsPublic { get; private set; } public OfferingPaymentMode PaymentMode { get; private set; } public int? PaymentFrequency { get; private set; } public PaymentFrequencyUnit? PaymentFrequencyUnit { get; private set; } public OfferingClassroomMode ClassroomMode { get; private set; } = OfferingClassroomMode.Scheduled; public DateTimeOffset? ClassroomAvailableFromUtc { get; private set; }
    public static CourseOffering Create(Guid academyId, Guid courseId, Guid teacherUserId, string name, string? description, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, decimal amount, int sessionCount, int capacity, string? schedule, OfferingPaymentMode paymentMode = OfferingPaymentMode.OneTime, int? paymentFrequency = null, PaymentFrequencyUnit? paymentFrequencyUnit = null, string? meetingLink = null) { if (academyId == Guid.Empty || courseId == Guid.Empty || teacherUserId == Guid.Empty) throw new Common.DomainException("offering.reference_required", "Academy, course and teacher are required."); if (endsAtUtc <= startsAtUtc) throw new Common.DomainException("offering.invalid_dates", "The end date must be later than the start date."); if (amount < 0) throw new Common.DomainException("offering.invalid_amount", "The amount cannot be negative."); if (sessionCount < 1) throw new Common.DomainException("offering.invalid_session_count", "At least one session is required."); if (capacity < 0) throw new Common.DomainException("offering.invalid_capacity", "Capacity cannot be negative."); ValidatePaymentTerms(amount, paymentMode, paymentFrequency, paymentFrequencyUnit); return new CourseOffering { AcademyId = academyId, CourseId = courseId, TeacherUserId = teacherUserId, Name = Backoffice.ManagedEntity.Required(name, 200), Description = (description ?? string.Empty).Trim(), StartsAtUtc = startsAtUtc, EndsAtUtc = endsAtUtc, Amount = amount, SessionCount = sessionCount, Capacity = capacity, Schedule = (schedule ?? string.Empty).Trim(), MeetingLink = NormalizeMeetingLink(meetingLink), PaymentMode = paymentMode, PaymentFrequency = paymentMode == OfferingPaymentMode.Subscription ? paymentFrequency : null, PaymentFrequencyUnit = paymentMode == OfferingPaymentMode.Subscription ? paymentFrequencyUnit : null, Status = OfferingStatus.Open, IsPublic = false }; }
    public void Update(Guid teacherUserId, string name, string? description, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, decimal amount, int sessionCount, int capacity, string? schedule, OfferingPaymentMode paymentMode = OfferingPaymentMode.OneTime, int? paymentFrequency = null, PaymentFrequencyUnit? paymentFrequencyUnit = null, string? meetingLink = null)
    {
        var updated = Create(AcademyId, CourseId, teacherUserId, name, description, startsAtUtc, endsAtUtc, amount, sessionCount, capacity, schedule, paymentMode, paymentFrequency, paymentFrequencyUnit, meetingLink);
        TeacherUserId = updated.TeacherUserId; Name = updated.Name; Description = updated.Description; StartsAtUtc = updated.StartsAtUtc; EndsAtUtc = updated.EndsAtUtc; Amount = updated.Amount; SessionCount = updated.SessionCount; Capacity = updated.Capacity; Schedule = updated.Schedule; MeetingLink = updated.MeetingLink; PaymentMode = updated.PaymentMode; PaymentFrequency = updated.PaymentFrequency; PaymentFrequencyUnit = updated.PaymentFrequencyUnit;
    }
    public void AssignTeacher(Guid teacherUserId)
    {
        if (teacherUserId == Guid.Empty) throw new Common.DomainException("offering.teacher_required", "Teacher is required.");
        TeacherUserId = teacherUserId;
    }
    public void SetPublication(bool isPublic) { if (isPublic && Status != OfferingStatus.Open) throw new Common.DomainException("offering.cannot_publish", "Only open offerings can be published."); IsPublic = isPublic; }
    public void SetStatus(OfferingStatus status)
    {
        if (status == OfferingStatus.Draft) throw new Common.DomainException("offering.invalid_status", "Draft is not a managed offering state.");
        Status = status;
        if (status != OfferingStatus.Open) IsPublic = false;
    }
    public void ConfigureClassroom(OfferingClassroomMode mode, DateTimeOffset? availableFromUtc)
    {
        if (mode == OfferingClassroomMode.Free)
        {
            if (!availableFromUtc.HasValue || availableFromUtc >= EndsAtUtc)
                throw new Common.DomainException("classroom.invalid_availability", "Free classroom availability must be before the offering expiration.");
            ClassroomAvailableFromUtc = availableFromUtc;
        }
        else
        {
            ClassroomAvailableFromUtc = null;
        }
        ClassroomMode = mode;
    }
    private static void ValidatePaymentTerms(decimal amount, OfferingPaymentMode mode, int? frequency, PaymentFrequencyUnit? unit)
    {
        if (mode == OfferingPaymentMode.OneTime && (frequency.HasValue || unit.HasValue)) throw new Common.DomainException("offering.invalid_payment_terms", "One-time offerings cannot have a payment frequency.");
        if (mode == OfferingPaymentMode.Subscription && (amount <= 0 || !frequency.HasValue || frequency < 1 || !unit.HasValue)) throw new Common.DomainException("offering.invalid_subscription_terms", "Subscriptions require a positive price and recurrence.");
    }
    private static string? NormalizeMeetingLink(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > 1000 || !Uri.TryCreate(normalized, UriKind.Absolute, out var uri) || uri.Scheme is not ("https" or "http")) throw new Common.DomainException("offering.invalid_meeting_link", "The meeting link must be a valid HTTP or HTTPS URL.");
        return uri.AbsoluteUri;
    }
}
public sealed class Enrollment
{
    private Enrollment() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid AcademyId { get; private set; } public Guid OfferingId { get; private set; } public Guid StudentUserId { get; private set; } public EnrollmentStatus Status { get; private set; } public decimal Amount { get; private set; } public int AvailableSessions { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; }

    public static Enrollment Create(Guid academyId, Guid offeringId, Guid studentUserId, decimal amount, int sessionCount, DateTimeOffset now)
    {
        if (academyId == Guid.Empty || offeringId == Guid.Empty || studentUserId == Guid.Empty) throw new Common.DomainException("enrollment.reference_required", "Academy, offering and student are required.");
        if (amount < 0 || sessionCount < 1) throw new Common.DomainException("enrollment.invalid_terms", "Enrollment terms are invalid.");
        var isFree = amount == 0m;
        return new Enrollment { AcademyId = academyId, OfferingId = offeringId, StudentUserId = studentUserId, Amount = amount, AvailableSessions = isFree ? sessionCount : 0, Status = isFree ? EnrollmentStatus.Active : EnrollmentStatus.Pending, CreatedAtUtc = now };
    }
    public void ConsumeSession() { if (Status != EnrollmentStatus.Active || AvailableSessions < 1) throw new Common.DomainException("enrollment.no_available_sessions", "The student has no available sessions."); AvailableSessions--; }
    public void Activate(int sessionCount) { if (Status != EnrollmentStatus.Pending || sessionCount < 1) throw new Common.DomainException("enrollment.cannot_activate", "Only a pending enrollment with valid sessions can be activated."); Status = EnrollmentStatus.Active; AvailableSessions = sessionCount; }
    public void CreditSessions(int sessionCount) { if (Status != EnrollmentStatus.Active || sessionCount < 1) throw new Common.DomainException("enrollment.cannot_credit_sessions", "Only an active enrollment can receive valid session credits."); AvailableSessions += sessionCount; }
    public void Suspend() { if (Status != EnrollmentStatus.Active) throw new Common.DomainException("enrollment.cannot_suspend", "Only an active enrollment can be suspended."); Status = EnrollmentStatus.Suspended; }
    public void Resume() { if (Status != EnrollmentStatus.Suspended) throw new Common.DomainException("enrollment.cannot_resume", "Only a suspended enrollment can be resumed."); Status = EnrollmentStatus.Active; }
    public void Complete() { if (Status != EnrollmentStatus.Active) throw new Common.DomainException("enrollment.cannot_complete", "Only an active enrollment can be completed."); Status = EnrollmentStatus.Completed; }
    public void Cancel() { if (Status is EnrollmentStatus.Cancelled or EnrollmentStatus.Completed) throw new Common.DomainException("enrollment.cannot_cancel", "This enrollment cannot be cancelled."); Status = EnrollmentStatus.Cancelled; }
}
public sealed class AcademyMembership
{
    private AcademyMembership() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AcademyId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset JoinedAtUtc { get; private set; }
    public DateTimeOffset? LeftAtUtc { get; private set; }
    public bool IsTeacher { get; private set; }

    public static AcademyMembership Join(Guid academyId, Guid userId, DateTimeOffset now)
    {
        if (academyId == Guid.Empty || userId == Guid.Empty)
            throw new Common.DomainException("academy_membership.reference_required", "Academy and user are required.");
        return new AcademyMembership { AcademyId = academyId, UserId = userId, JoinedAtUtc = now };
    }

    public void Reactivate(DateTimeOffset now)
    {
        JoinedAtUtc = now;
        LeftAtUtc = null;
    }

    public void Leave(DateTimeOffset now)
    {
        if (LeftAtUtc is null) LeftAtUtc = now;
        IsTeacher = false;
    }

    public void AssignTeacher(DateTimeOffset now)
    {
        if (LeftAtUtc is not null) Reactivate(now);
        IsTeacher = true;
    }

    public void RevokeTeacher() => IsTeacher = false;
}
public sealed class EnrollmentPayment
{
    private EnrollmentPayment() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EnrollmentId { get; private set; }
    public Guid AcademyId { get; private set; }
    public Guid StudentUserId { get; private set; }
    public decimal Amount { get; private set; }
    public string Reference { get; private set; } = string.Empty;
    public string? ProofUrl { get; private set; }
    public string? ManagedProofKey { get; private set; }
    /// <summary>Immutable provider transaction identifier used for webhook idempotency.</summary>
    public string? ProviderPaymentId { get; private set; }
    /// <summary>Safe proof-link projection for historical data; the persisted audit value is never rewritten.</summary>
    public string? PublicProofUrl => TryNormalizeUrl(ProofUrl, out var normalized) ? normalized : null;
    public PaymentStatus Status { get; private set; }
    public string ReviewNote { get; private set; } = string.Empty;
    public Guid? ReviewedByUserId { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }

    public static EnrollmentPayment Submit(Guid enrollmentId, Guid academyId, Guid studentUserId, decimal amount, string? reference, string? proofUrl, DateTimeOffset now, string? managedProofKey = null)
    {
        if (enrollmentId == Guid.Empty || academyId == Guid.Empty || studentUserId == Guid.Empty || amount <= 0) throw new Common.DomainException("payment.invalid", "Payment data is invalid.");
        var normalizedReference = (reference ?? string.Empty).Trim();
        if (normalizedReference.Length is < 3 or > 160) throw new Common.DomainException("payment.invalid_reference", "Payment reference must have from 3 to 160 characters.");
        return new EnrollmentPayment { EnrollmentId = enrollmentId, AcademyId = academyId, StudentUserId = studentUserId, Amount = amount, Reference = normalizedReference, ProofUrl = NormalizeUrl(proofUrl), ManagedProofKey = NormalizeManagedProofKey(managedProofKey), Status = PaymentStatus.Submitted, SubmittedAtUtc = now };
    }
    public void Resubmit(string? reference, string? proofUrl, DateTimeOffset now, string? managedProofKey = null)
    {
        if (Status != PaymentStatus.Rejected) throw new Common.DomainException("payment.cannot_resubmit", "Only rejected payments can be submitted again.");
        var normalizedReference = (reference ?? string.Empty).Trim();
        if (normalizedReference.Length is < 3 or > 160) throw new Common.DomainException("payment.invalid_reference", "Payment reference must have from 3 to 160 characters.");
        Reference = normalizedReference; ProofUrl = NormalizeUrl(proofUrl); ManagedProofKey = NormalizeManagedProofKey(managedProofKey); Status = PaymentStatus.Submitted; ReviewNote = string.Empty; ReviewedByUserId = null; ReviewedAtUtc = null; SubmittedAtUtc = now;
    }
    public void RegisterProviderPayment(string providerPaymentId)
    {
        var normalized = (providerPaymentId ?? string.Empty).Trim();
        if (normalized.Length is < 1 or > 200) throw new Common.DomainException("payment.invalid_provider_payment", "The provider payment identifier is invalid.");
        if (ProviderPaymentId is not null && !string.Equals(ProviderPaymentId, normalized, StringComparison.Ordinal)) throw new Common.DomainException("payment.provider_payment_already_registered", "The payment is already associated with another provider transaction.");
        ProviderPaymentId = normalized;
    }
    public void Approve(Guid reviewer, string? note, DateTimeOffset now) => Review(reviewer, note, now, PaymentStatus.Approved);
    /// <summary>Records an approved provider payment. The provider response, not the browser, is authoritative.</summary>
    public void ApproveByProvider(string? note, DateTimeOffset now)
    {
        if (Status == PaymentStatus.Approved) return;
        if (Status != PaymentStatus.Submitted) throw new Common.DomainException("payment.cannot_provider_approve", "Only a submitted payment can be approved by a provider.");
        Status = PaymentStatus.Approved; ReviewNote = (note ?? string.Empty).Trim(); ReviewedByUserId = null; ReviewedAtUtc = now;
    }
    public void Reject(Guid reviewer, string? note, DateTimeOffset now) => Review(reviewer, note, now, PaymentStatus.Rejected);
    private void Review(Guid reviewer, string? note, DateTimeOffset now, PaymentStatus status)
    {
        if (reviewer == Guid.Empty || Status != PaymentStatus.Submitted) throw new Common.DomainException("payment.cannot_review", "Only submitted payments can be reviewed.");
        var normalizedNote = (note ?? string.Empty).Trim();
        if (normalizedNote.Length > 1000) throw new Common.DomainException("payment.review_note_too_long", "Payment review note cannot exceed 1000 characters.");
        Status = status; ReviewNote = normalizedNote; ReviewedByUserId = reviewer; ReviewedAtUtc = now;
    }
    private static string? NormalizeManagedProofKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim();
        if (normalized.Length > 300 || !System.Text.RegularExpressions.Regex.IsMatch(normalized, "^[a-f0-9]{32}/[a-f0-9]{32}/[a-f0-9]{32}\\.(pdf|png|jpg)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new Common.DomainException("payment.invalid_managed_proof", "Managed proof reference is invalid.");
        return normalized;
    }
    private static string? NormalizeUrl(string? value)
    {
        if (TryNormalizeUrl(value, out var normalized)) return normalized;
        throw new Common.DomainException("payment.invalid_proof_url", "Proof URL must be a valid HTTPS URL without embedded credentials.");
    }

    private static bool TryNormalizeUrl(string? value, out string? normalized)
    {
        normalized = null;
        if (string.IsNullOrWhiteSpace(value)) return true;
        var candidate = value.Trim();
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(uri.UserInfo) || candidate.Length > 1000) return false;
        normalized = uri.AbsoluteUri;
        return true;
    }
}
public sealed class EnrollmentSubscription
{
    private EnrollmentSubscription() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid EnrollmentId { get; private set; }
    public Guid AcademyId { get; private set; }
    public Guid StudentUserId { get; private set; }
    public decimal Amount { get; private set; }
    public int Frequency { get; private set; }
    public PaymentFrequencyUnit FrequencyUnit { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public string? ExternalSubscriptionId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset? UpdatedAtUtc { get; private set; }
    public Guid? CancelledByUserId { get; private set; }
    public string CancellationNote { get; private set; } = string.Empty;
    public static EnrollmentSubscription Create(Guid enrollmentId, Guid academyId, Guid studentUserId, decimal amount, int frequency, PaymentFrequencyUnit frequencyUnit, DateTimeOffset now)
    {
        if (enrollmentId == Guid.Empty || academyId == Guid.Empty || studentUserId == Guid.Empty || amount <= 0 || frequency < 1) throw new Common.DomainException("subscription.invalid", "Subscription data is invalid.");
        return new EnrollmentSubscription { EnrollmentId = enrollmentId, AcademyId = academyId, StudentUserId = studentUserId, Amount = amount, Frequency = frequency, FrequencyUnit = frequencyUnit, Status = SubscriptionStatus.PendingProvider, CreatedAtUtc = now };
    }
    public void RegisterProviderReference(string reference, DateTimeOffset now)
    {
        if (Status != SubscriptionStatus.PendingProvider || string.IsNullOrWhiteSpace(reference) || reference.Trim().Length > 200) throw new Common.DomainException("subscription.invalid_provider_reference", "Subscription provider reference is invalid.");
        ExternalSubscriptionId = reference.Trim(); Status = SubscriptionStatus.PendingAuthorization; UpdatedAtUtc = now;
    }
    public void ApplyProviderStatus(string? status, DateTimeOffset now)
    {
        var normalized = (status ?? string.Empty).Trim().ToLowerInvariant();
        Status = normalized switch
        {
            "authorized" => SubscriptionStatus.Active,
            "paused" => SubscriptionStatus.Paused,
            "cancelled" => SubscriptionStatus.Cancelled,
            _ => SubscriptionStatus.PendingAuthorization
        };
        UpdatedAtUtc = now;
    }
    /// <summary>
    /// Cancels only the local pre-provider intent. Once a provider reference has
    /// been registered, cancellation must be coordinated with that provider.
    /// </summary>
    public void CancelBeforeProviderRegistration(DateTimeOffset now)
    {
        if (Status != SubscriptionStatus.PendingProvider || !string.IsNullOrEmpty(ExternalSubscriptionId))
            throw new Common.DomainException("subscription.provider_cancellation_required", "A registered subscription must be cancelled through the payment provider.");
        Status = SubscriptionStatus.Cancelled;
        UpdatedAtUtc = now;
    }
    public void CancelLocally(Guid actorUserId, string? note, DateTimeOffset now)
    {
        var normalizedNote = (note ?? string.Empty).Trim();
        if (actorUserId == Guid.Empty || normalizedNote.Length is < 3 or > 1000) throw new Common.DomainException("subscription.invalid_cancellation_note", "A cancellation note of 3 to 1000 characters is required.");
        CancelBeforeProviderRegistration(now);
        CancelledByUserId = actorUserId;
        CancellationNote = normalizedNote;
    }
}
public sealed class ClassroomSession
{
    private const string StandardFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    private ClassroomSession() { } public Guid Id { get; private set; } = Guid.NewGuid(); public Guid AcademyId { get; private set; } public Guid OfferingId { get; private set; } public Guid TeacherUserId { get; private set; } public Guid? WhiteControllerUserId { get; private set; } public Guid? BlackControllerUserId { get; private set; } public DateTimeOffset StartsAtUtc { get; private set; } public DateTimeOffset EndsAtUtc { get; private set; } public ClassroomStatus Status { get; private set; } public string? MeetingUrl { get; private set; } public bool IsTransmissionActive { get; private set; } public DateTimeOffset? TransmissionStartedAtUtc { get; private set; } public DateTimeOffset? TransmissionEndedAtUtc { get; private set; } public string CurrentFen { get; private set; } = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1"; public string? CurrentPgn { get; private set; } public string? PgnInitialFen { get; private set; } public string? PgnSelectedPath { get; private set; } public int PgnMainlineMoveCount { get; private set; } public int PgnVariationCount { get; private set; } public string? LastMoveFrom { get; private set; } public string? LastMoveTo { get; private set; } public long BoardRevision { get; private set; } public long AnnotationRevision { get; private set; } public byte[] RowVersion { get; private set; } = [];
    public static ClassroomSession Create(Guid academyId, Guid offeringId, Guid teacherUserId, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc, string jitsiDomain) { if (academyId == Guid.Empty || offeringId == Guid.Empty || teacherUserId == Guid.Empty) throw new Common.DomainException("classroom.reference_required", "Academy, offering and teacher are required."); if (endsAtUtc <= startsAtUtc) throw new Common.DomainException("classroom.invalid_dates", "The end date must be later than the start date."); var session = new ClassroomSession { AcademyId = academyId, OfferingId = offeringId, TeacherUserId = teacherUserId, StartsAtUtc = startsAtUtc, EndsAtUtc = endsAtUtc, Status = ClassroomStatus.Scheduled }; if (!TryBuildMeetingUrl(jitsiDomain, offeringId, session.Id, out var meetingUrl)) throw new Common.DomainException("classroom.invalid_jitsi_domain", "The Jitsi domain is invalid."); session.MeetingUrl = meetingUrl; return session; }
    /// <summary>Only emits the deterministic room issued for this session by the configured provider domain.</summary>
    public string? PublicMeetingUrl(string jitsiDomain)
    {
        if (!TryBuildMeetingUrl(jitsiDomain, OfferingId, Id, out var expected) || !Uri.TryCreate(MeetingUrl, UriKind.Absolute, out var persisted) || !Uri.TryCreate(expected, UriKind.Absolute, out var configured)) return null;
        return persisted.Scheme == Uri.UriSchemeHttps && persisted.Port == 443 && string.IsNullOrEmpty(persisted.UserInfo) && string.IsNullOrEmpty(persisted.Query) && string.IsNullOrEmpty(persisted.Fragment) && string.Equals(persisted.Host, configured.Host, StringComparison.OrdinalIgnoreCase) && string.Equals(persisted.AbsolutePath, configured.AbsolutePath, StringComparison.Ordinal) ? expected : null;
    }
    private static bool TryBuildMeetingUrl(string? jitsiDomain, Guid offeringId, Guid sessionId, out string meetingUrl)
    {
        meetingUrl = string.Empty;
        var domain = (jitsiDomain ?? string.Empty).Trim().TrimEnd('/');
        if (!Uri.TryCreate($"https://{domain}", UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps || baseUri.Port != 443 || !string.Equals(baseUri.Host, domain, StringComparison.OrdinalIgnoreCase) || !string.IsNullOrEmpty(baseUri.UserInfo) || baseUri.AbsolutePath != "/" || !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment)) return false;
        meetingUrl = $"https://{baseUri.Host}/XT.Lexon.Session.C_{offeringId:N}_S_{sessionId:N}";
        return true;
    }
    public void Open() { if (Status != ClassroomStatus.Scheduled) throw new Common.DomainException("classroom.cannot_open", "Only a scheduled classroom can be opened."); Status = ClassroomStatus.Open; IsTransmissionActive = false; TransmissionStartedAtUtc = null; TransmissionEndedAtUtc = null; }
    public void StartTransmission(DateTimeOffset now) { if (Status != ClassroomStatus.Open) throw new Common.DomainException("classroom.transmission_not_open", "The classroom must be open before starting its transmission."); if (IsTransmissionActive) return; IsTransmissionActive = true; TransmissionStartedAtUtc = now; TransmissionEndedAtUtc = null; }
    public void EndTransmission(DateTimeOffset now) { if (!IsTransmissionActive) return; IsTransmissionActive = false; TransmissionEndedAtUtc = now; }
    public void AssignTeacher(Guid teacherUserId) { if (teacherUserId == Guid.Empty) throw new Common.DomainException("classroom.teacher_required", "Teacher is required."); if (Status is ClassroomStatus.Closed or ClassroomStatus.Cancelled) throw new Common.DomainException("classroom.teacher_assignment_locked", "A closed or cancelled classroom keeps its historical teacher."); TeacherUserId = teacherUserId; }
    public void Close() { if (Status != ClassroomStatus.Open) throw new Common.DomainException("classroom.cannot_close", "Only an open classroom can be closed."); EndTransmission(DateTimeOffset.UtcNow); WhiteControllerUserId = null; BlackControllerUserId = null; Status = ClassroomStatus.Closed; }
    public void Cancel() { if (Status != ClassroomStatus.Scheduled) throw new Common.DomainException("classroom.cannot_cancel", "Only a scheduled classroom can be cancelled."); Status = ClassroomStatus.Cancelled; }
    public void ApplyBoardMove(long expectedRevision, string fenAfter, string from, string to, string san)
    {
        if (expectedRevision != BoardRevision) throw new Common.DomainException("classroom.board_conflict", "The classroom board has changed.");
        if (string.IsNullOrWhiteSpace(fenAfter)) throw new Common.DomainException("classroom.invalid_board", "The classroom board is invalid.");
        var normalizedFrom = from.Trim().ToLowerInvariant();
        var normalizedTo = to.Trim().ToLowerInvariant();
        var normalizedSan = (san ?? string.Empty).Trim();
        if (!IsBoardSquare(normalizedFrom) || !IsBoardSquare(normalizedTo) || normalizedFrom == normalizedTo) throw new Common.DomainException("classroom.invalid_board_move", "The classroom board move is invalid.");
        if (normalizedSan.Length is 0 or > 32) throw new Common.DomainException("classroom.invalid_board_move", "The classroom board move notation is invalid.");

        AppendBoardMoveToPgn(normalizedSan);
        CurrentFen = ClassroomFen.Normalize(fenAfter);
        LastMoveFrom = normalizedFrom;
        LastMoveTo = normalizedTo;
        BoardRevision++;
    }
    public Guid EffectiveWhiteControllerUserId => WhiteControllerUserId ?? TeacherUserId;
    public Guid EffectiveBlackControllerUserId => BlackControllerUserId ?? TeacherUserId;
    public void AssignBoardColor(string color, Guid participantUserId, long expectedRevision)
    {
        EnsureBoardAssignmentCanChange(expectedRevision);
        if (participantUserId == Guid.Empty) throw new Common.DomainException("classroom.board_controller_required", "A classroom participant is required.");
        switch ((color ?? string.Empty).Trim().ToLowerInvariant())
        {
            case "white": WhiteControllerUserId = EffectiveWhiteControllerUserId == participantUserId ? null : participantUserId; break;
            case "black": BlackControllerUserId = EffectiveBlackControllerUserId == participantUserId ? null : participantUserId; break;
            default: throw new Common.DomainException("classroom.board_controller_color_invalid", "The classroom board color is invalid.");
        }
        BoardRevision++;
    }
    public void AssignBoardToTeacher(long expectedRevision)
    {
        EnsureBoardAssignmentCanChange(expectedRevision);
        WhiteControllerUserId = null;
        BlackControllerUserId = null;
        BoardRevision++;
    }
    public void EnsureCanMoveBoard(Guid actorUserId)
    {
        if (Status != ClassroomStatus.Open) throw new Common.DomainException("classroom.board_not_open", "The classroom must be open to move the board.");
        var fields = CurrentFen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var controller = fields.ElementAtOrDefault(1) == "b" ? EffectiveBlackControllerUserId : EffectiveWhiteControllerUserId;
        if (actorUserId != controller) throw new Common.DomainException("classroom.board_color_not_assigned", "No tienes asignado el color que debe mover.");
    }
    private void EnsureBoardAssignmentCanChange(long expectedRevision)
    {
        if (Status != ClassroomStatus.Open) throw new Common.DomainException("classroom.board_assignment_not_open", "Primero inicia la sesión para asignar las piezas.");
        if (expectedRevision != BoardRevision) throw new Common.DomainException("classroom.board_conflict", "The classroom board has changed.");
    }
    public void LoadBoardFen(long expectedRevision, string fen) { if (expectedRevision != BoardRevision) throw new Common.DomainException("classroom.board_conflict", "The classroom board has changed."); CurrentFen = ClassroomFen.Normalize(fen); ClearImportedPgn(); LastMoveFrom = null; LastMoveTo = null; BoardRevision++; }
    public void LoadBoardPgn(long expectedRevision, string pgn, string initialFen, string selectedFen, string selectedPath, int mainlineMoveCount, int variationCount)
    {
        if (expectedRevision != BoardRevision) throw new Common.DomainException("classroom.board_conflict", "The classroom board has changed.");
        var normalizedPgn = (pgn ?? string.Empty).Trim();
        var normalizedPath = (selectedPath ?? string.Empty).Trim();
        if (normalizedPgn.Length is 0 or > 65535 || normalizedPath.Length is 0 or > 65535 || mainlineMoveCount < 1 || variationCount < 0) throw new Common.DomainException("classroom.invalid_pgn", "El PGN del aula no es válido.");
        CurrentFen = ClassroomFen.Normalize(selectedFen);
        PgnInitialFen = ClassroomFen.Normalize(initialFen);
        CurrentPgn = normalizedPgn;
        PgnSelectedPath = normalizedPath;
        PgnMainlineMoveCount = mainlineMoveCount;
        PgnVariationCount = variationCount;
        LastMoveFrom = null;
        LastMoveTo = null;
        BoardRevision++;
    }
    public void SelectBoardPgnNode(long expectedRevision, string path, string fen)
    {
        if (expectedRevision != BoardRevision) throw new Common.DomainException("classroom.board_conflict", "The classroom board has changed.");
        var normalizedPath = (path ?? string.Empty).Trim();
        if (CurrentPgn is null || normalizedPath.Length is 0 or > 65535) throw new Common.DomainException("classroom.invalid_pgn_node", "La jugada seleccionada no existe.");
        CurrentFen = ClassroomFen.Normalize(fen); PgnSelectedPath = normalizedPath; LastMoveFrom = null; LastMoveTo = null; BoardRevision++;
    }
    private void ClearImportedPgn() { CurrentPgn = null; PgnInitialFen = null; PgnSelectedPath = null; PgnMainlineMoveCount = 0; PgnVariationCount = 0; }
    private void AppendBoardMoveToPgn(string san)
    {
        var existing = (CurrentPgn ?? string.Empty).Trim();
        if (existing.Length == 0)
        {
            var initialFen = ClassroomFen.Normalize(CurrentFen);
            var headers = "[Event \"Classroom\"]\n[Result \"*\"]";
            if (!string.Equals(initialFen, StandardFen, StringComparison.Ordinal))
                headers += $"\n[SetUp \"1\"]\n[FEN \"{initialFen.Replace("\"", "\\\"", StringComparison.Ordinal)}\"]";
            var created = $"{headers}\n\n{FormatPgnMove(initialFen, san, true)} *";
            if (created.Length > 65535) throw new Common.DomainException("classroom.invalid_pgn", "El PGN del aula excede el tamaño permitido.");
            PgnInitialFen = initialFen;
            PgnSelectedPath = "0";
            CurrentPgn = created;
            PgnMainlineMoveCount = 1;
            PgnVariationCount = 0;
            return;
        }

        foreach (var result in new[] { "1/2-1/2", "1-0", "0-1", "*" })
        {
            if (!existing.EndsWith(result, StringComparison.Ordinal)) continue;
            existing = existing[..^result.Length].TrimEnd();
            break;
        }
        var extended = $"{existing} {FormatPgnMove(CurrentFen, san, false)} *";
        if (extended.Length > 65535) throw new Common.DomainException("classroom.invalid_pgn", "El PGN del aula excede el tamaño permitido.");
        CurrentPgn = extended;
        PgnSelectedPath = string.IsNullOrWhiteSpace(PgnSelectedPath)
            ? string.Join("/", Enumerable.Repeat("0", PgnMainlineMoveCount + 1))
            : $"{PgnSelectedPath}/0";
        PgnMainlineMoveCount++;
    }
    private static string FormatPgnMove(string fen, string san, bool first)
    {
        var fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var side = fields.ElementAtOrDefault(1) ?? "w";
        var fullmove = int.TryParse(fields.ElementAtOrDefault(5), out var parsed) && parsed > 0 ? parsed : 1;
        return side == "w" ? $"{fullmove}. {san}" : first ? $"{fullmove}... {san}" : san;
    }
    private static bool IsBoardSquare(string value) => value.Length == 2 && value[0] is >= 'a' and <= 'h' && value[1] is >= '1' and <= '8';
    public void ApplyAnnotationChange(long expectedRevision) { if (expectedRevision != AnnotationRevision) throw new Common.DomainException("classroom.annotation_conflict", "The classroom board annotations have changed."); AnnotationRevision++; }
}

public enum ClassroomBoardAnnotationKind { Arrow, Square }

public sealed class ClassroomBoardAnnotation
{
    private ClassroomBoardAnnotation() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClassroomSessionId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public ClassroomBoardAnnotationKind Kind { get; private set; }
    public string FromSquare { get; private set; } = string.Empty;
    public string? ToSquare { get; private set; }
    public string Color { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static ClassroomBoardAnnotation Create(Guid classroomSessionId, Guid authorUserId, string? kind, string? fromSquare, string? toSquare, string? color, DateTimeOffset createdAtUtc)
    {
        if (classroomSessionId == Guid.Empty || authorUserId == Guid.Empty) throw new Common.DomainException("classroom.annotation_invalid", "The classroom annotation is invalid.");
        if (!Enum.TryParse<ClassroomBoardAnnotationKind>((kind ?? string.Empty).Trim(), true, out var resolvedKind)) throw new Common.DomainException("classroom.annotation_invalid_kind", "The annotation kind is invalid.");
        var from = NormalizeSquare(fromSquare);
        var to = string.IsNullOrWhiteSpace(toSquare) ? null : NormalizeSquare(toSquare);
        if (resolvedKind == ClassroomBoardAnnotationKind.Arrow && (to is null || to == from)) throw new Common.DomainException("classroom.annotation_invalid_arrow", "An arrow requires different origin and destination squares.");
        if (resolvedKind == ClassroomBoardAnnotationKind.Square && to is not null) throw new Common.DomainException("classroom.annotation_invalid_square", "A square annotation cannot have a destination.");
        var resolvedColor = (color ?? string.Empty).Trim().ToLowerInvariant();
        if (resolvedColor is not ("yellow" or "green" or "red" or "blue" or "gold")) throw new Common.DomainException("classroom.annotation_invalid_color", "The annotation color is invalid.");
        return new ClassroomBoardAnnotation { ClassroomSessionId = classroomSessionId, AuthorUserId = authorUserId, Kind = resolvedKind, FromSquare = from, ToSquare = to, Color = resolvedColor, CreatedAtUtc = createdAtUtc };
    }

    private static string NormalizeSquare(string? value)
    {
        var square = (value ?? string.Empty).Trim().ToLowerInvariant();
        if (square.Length != 2 || square[0] is < 'a' or > 'h' || square[1] is < '1' or > '8') throw new Common.DomainException("classroom.annotation_invalid_square", "The board square is invalid.");
        return square;
    }
}
public sealed class ClassroomAttendance
{
    private ClassroomAttendance() { } public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ClassroomSessionId { get; private set; } public Guid StudentUserId { get; private set; } public DateTimeOffset? JoinedAtUtc { get; private set; } public DateTimeOffset? LeftAtUtc { get; private set; } public DateTimeOffset? HandRaisedAtUtc { get; private set; } public bool IsMicrophoneAuthorized { get; private set; } public bool IsMicrophoneActive { get; private set; } public DateTimeOffset? ModerationUpdatedAtUtc { get; private set; }
    public static ClassroomAttendance Join(Guid classroomSessionId, Guid studentUserId, DateTimeOffset now) { if (classroomSessionId == Guid.Empty || studentUserId == Guid.Empty) throw new Common.DomainException("attendance.reference_required", "Classroom and student are required."); return new ClassroomAttendance { ClassroomSessionId = classroomSessionId, StudentUserId = studentUserId, JoinedAtUtc = now }; }
    public void Leave(DateTimeOffset now) { if (JoinedAtUtc is null || now < JoinedAtUtc.Value) throw new Common.DomainException("attendance.invalid_leave", "Attendance cannot be closed before it starts."); LeftAtUtc ??= now; }
    public void RaiseHand(DateTimeOffset now) { EnsureActive(); HandRaisedAtUtc ??= now; ModerationUpdatedAtUtc = now; }
    public void ClearRaisedHand(DateTimeOffset now) { HandRaisedAtUtc = null; ModerationUpdatedAtUtc = now; }
    public void AuthorizeMicrophone(bool authorized, DateTimeOffset now) { EnsureActive(); IsMicrophoneAuthorized = authorized; IsMicrophoneActive = authorized && IsMicrophoneActive; if (authorized) HandRaisedAtUtc = null; ModerationUpdatedAtUtc = now; }
    public void SetMicrophoneActive(bool active, DateTimeOffset now) { EnsureActive(); if (active && !IsMicrophoneAuthorized) throw new Common.DomainException("classroom.microphone_not_authorized", "The microphone is not authorized for this student."); IsMicrophoneActive = active; ModerationUpdatedAtUtc = now; }
    public void ClearModeration(DateTimeOffset now) { HandRaisedAtUtc = null; IsMicrophoneAuthorized = false; IsMicrophoneActive = false; ModerationUpdatedAtUtc = now; }
    private void EnsureActive() { if (JoinedAtUtc is null || LeftAtUtc is not null) throw new Common.DomainException("classroom.attendance_required", "Active classroom attendance is required."); }
}
public sealed class ClassroomMessage
{
    private ClassroomMessage() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClassroomSessionId { get; private set; }
    public Guid SenderUserId { get; private set; }
    // A client command key is optional only for compatibility with historic local callers.
    // When present, persistence makes it idempotent for this sender and classroom.
    public Guid? CommandId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public string? AttachmentKey { get; private set; }
    public string? AttachmentFileName { get; private set; }
    public string? AttachmentContentType { get; private set; }
    public DateTimeOffset SentAtUtc { get; private set; }

    public static ClassroomMessage Create(Guid classroomSessionId, Guid senderUserId, string? body, DateTimeOffset sentAtUtc, Guid? commandId = null, string? attachmentKey = null, string? attachmentFileName = null, string? attachmentContentType = null)
    {
        var normalized = (body ?? string.Empty).Trim();
        var hasAttachment = !string.IsNullOrWhiteSpace(attachmentKey) || !string.IsNullOrWhiteSpace(attachmentFileName) || !string.IsNullOrWhiteSpace(attachmentContentType);
        if (classroomSessionId == Guid.Empty || senderUserId == Guid.Empty || normalized.Length > 1200 || (normalized.Length == 0 && !hasAttachment))
            throw new Common.DomainException("classroom_message.invalid", "The classroom message is invalid.");
        if (commandId == Guid.Empty)
            throw new Common.DomainException("classroom_message.invalid_command", "The classroom message command identifier is invalid.");
        if (hasAttachment && (string.IsNullOrWhiteSpace(attachmentKey) || string.IsNullOrWhiteSpace(attachmentFileName) || string.IsNullOrWhiteSpace(attachmentContentType) || attachmentKey.Length > 240 || attachmentFileName.Length > 180 || attachmentContentType.Length > 80))
            throw new Common.DomainException("classroom_message.invalid_attachment", "The classroom message attachment is invalid.");
        return new ClassroomMessage { ClassroomSessionId = classroomSessionId, SenderUserId = senderUserId, CommandId = commandId, Body = normalized, AttachmentKey = hasAttachment ? attachmentKey!.Trim() : null, AttachmentFileName = hasAttachment ? attachmentFileName!.Trim() : null, AttachmentContentType = hasAttachment ? attachmentContentType!.Trim() : null, SentAtUtc = sentAtUtc };
    }
}
public sealed class ClassroomAssignment
{
    private ClassroomAssignment() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ClassroomSessionId { get; private set; } public Guid? PuzzleId { get; private set; } public DateTimeOffset? StartsAtUtc { get; private set; } public DateTimeOffset? DueAtUtc { get; private set; } public int DurationMinutes { get; private set; } public int MaximumAttempts { get; private set; } public decimal CorrectScore { get; private set; } public decimal IncorrectScore { get; private set; } public string Instructions { get; private set; } = string.Empty;
    public string Source { get; private set; } = "preloaded"; public string PuzzleCodeSnapshot { get; private set; } = string.Empty; public string PuzzleNameSnapshot { get; private set; } = string.Empty; public string PuzzleHintSnapshot { get; private set; } = string.Empty; public string PuzzleInitialMoveSnapshot { get; private set; } = string.Empty; public string PuzzleFinalMoveSnapshot { get; private set; } = string.Empty; public string PuzzleSolutionMovesSnapshot { get; private set; } = string.Empty; public string PuzzleFenSnapshot { get; private set; } = string.Empty; public string PuzzlePgnSnapshot { get; private set; } = string.Empty; public string BoardFenSnapshot { get; private set; } = string.Empty; public string BoardPgnSnapshot { get; private set; } = string.Empty; public string BoardPgnSelectedPathSnapshot { get; private set; } = string.Empty; public long BoardRevisionSnapshot { get; private set; }
    public static ClassroomAssignment Create(Guid classroomSessionId, Guid puzzleId, DateTimeOffset? dueAtUtc, int maximumAttempts, decimal correctScore = 100m, decimal incorrectScore = 0m, string? instructions = null, string? puzzleCode = null, string? puzzleName = null, string? puzzleHint = null, string? puzzleInitialMove = null, string? puzzleFinalMove = null, string? puzzleSolutionMoves = null, string? puzzleFen = null, string? puzzlePgn = null, string? boardFen = null, string? boardPgn = null, string? boardPgnSelectedPath = null, long boardRevision = 0, string source = "preloaded", int durationMinutes = 0, DateTimeOffset? startsAtUtc = null)
    {
        if (classroomSessionId == Guid.Empty || puzzleId == Guid.Empty || maximumAttempts < 1 || correctScore < 0 || incorrectScore < 0 || boardRevision < 0 || durationMinutes is < 0 or > 1440) throw new Common.DomainException("assignment.invalid", "Assignment is invalid.");
        return CreateCore(classroomSessionId, puzzleId, dueAtUtc, maximumAttempts, correctScore, incorrectScore, instructions, puzzleCode, puzzleName, puzzleHint, puzzleInitialMove, puzzleFinalMove, puzzleSolutionMoves, puzzleFen, puzzlePgn, boardFen, boardPgn, boardPgnSelectedPath, boardRevision, source, durationMinutes, startsAtUtc);
    }
    public static ClassroomAssignment CreateFromPgn(Guid classroomSessionId, string source, string code, string name, string initialFen, string pgn, string solutionMoves, DateTimeOffset? dueAtUtc, int maximumAttempts, decimal correctScore = 100m, decimal incorrectScore = 0m, string? instructions = null, string? boardFen = null, string? boardPgn = null, string? boardPgnSelectedPath = null, long boardRevision = 0, int durationMinutes = 0, DateTimeOffset? startsAtUtc = null)
    {
        var normalizedSource = Normalize(source, 40);
        if (normalizedSource is not ("last" or "file") || string.IsNullOrWhiteSpace(initialFen) || string.IsNullOrWhiteSpace(pgn) || string.IsNullOrWhiteSpace(solutionMoves))
            throw new Common.DomainException("assignment.recorded_pgn_invalid", "The recorded PGN assignment is invalid.");
        return CreateCore(classroomSessionId, null, dueAtUtc, maximumAttempts, correctScore, incorrectScore, instructions, code, name, null, null, null, solutionMoves, initialFen, pgn, boardFen, boardPgn, boardPgnSelectedPath, boardRevision, normalizedSource, durationMinutes, startsAtUtc);
    }
    private static ClassroomAssignment CreateCore(Guid classroomSessionId, Guid? puzzleId, DateTimeOffset? dueAtUtc, int maximumAttempts, decimal correctScore, decimal incorrectScore, string? instructions, string? puzzleCode, string? puzzleName, string? puzzleHint, string? puzzleInitialMove, string? puzzleFinalMove, string? puzzleSolutionMoves, string? puzzleFen, string? puzzlePgn, string? boardFen, string? boardPgn, string? boardPgnSelectedPath, long boardRevision, string source, int durationMinutes, DateTimeOffset? startsAtUtc)
    {
        if (classroomSessionId == Guid.Empty || maximumAttempts < 1 || correctScore < 0 || incorrectScore < 0 || boardRevision < 0 || durationMinutes is < 0 or > 1440) throw new Common.DomainException("assignment.invalid", "Assignment is invalid.");
        if (durationMinutes > 0 && !startsAtUtc.HasValue) throw new Common.DomainException("assignment.schedule_required", "A timed assignment requires a synchronized start.");
        var synchronizedDueAtUtc = durationMinutes > 0 ? startsAtUtc!.Value.AddMinutes(durationMinutes) : dueAtUtc;
        if (startsAtUtc.HasValue && synchronizedDueAtUtc.HasValue && synchronizedDueAtUtc <= startsAtUtc) throw new Common.DomainException("assignment.schedule_invalid", "The assignment schedule is invalid.");
        var text = Normalize(instructions, 2000, "assignment.instructions_too_long", "Assignment instructions cannot exceed 2000 characters.");
        var normalizedSource = Normalize(source, 40, "assignment.snapshot_invalid", "The assignment source is invalid.");
        if (normalizedSource.Length == 0) normalizedSource = "preloaded";
        return new ClassroomAssignment
        {
            ClassroomSessionId = classroomSessionId, PuzzleId = puzzleId, StartsAtUtc = startsAtUtc, DueAtUtc = synchronizedDueAtUtc, DurationMinutes = durationMinutes, MaximumAttempts = maximumAttempts, CorrectScore = correctScore, IncorrectScore = incorrectScore, Instructions = text,
            Source = normalizedSource, PuzzleCodeSnapshot = Normalize(puzzleCode, 80), PuzzleNameSnapshot = Normalize(puzzleName, 200), PuzzleHintSnapshot = Normalize(puzzleHint, 2000), PuzzleInitialMoveSnapshot = Normalize(puzzleInitialMove, 50), PuzzleFinalMoveSnapshot = Normalize(puzzleFinalMove, 50), PuzzleSolutionMovesSnapshot = Normalize(puzzleSolutionMoves, 2000), PuzzleFenSnapshot = Normalize(puzzleFen, 500), PuzzlePgnSnapshot = Normalize(puzzlePgn, 65535), BoardFenSnapshot = Normalize(boardFen, 500), BoardPgnSnapshot = Normalize(boardPgn, 20000), BoardPgnSelectedPathSnapshot = Normalize(boardPgnSelectedPath, 2000), BoardRevisionSnapshot = boardRevision
        };
    }
    public bool HasStarted(DateTimeOffset now) => !StartsAtUtc.HasValue || now >= StartsAtUtc.Value;
    public bool HasExpired(DateTimeOffset now) => DueAtUtc.HasValue && now >= DueAtUtc.Value;
    private static string Normalize(string? value, int maximumLength, string code = "assignment.snapshot_invalid", string message = "The assignment snapshot is invalid.") { var normalized = (value ?? string.Empty).Trim(); if (normalized.Length > maximumLength) throw new Common.DomainException(code, message); return normalized; }
}

public sealed class ClassroomAssignmentRubricCriterion
{
    private ClassroomAssignmentRubricCriterion() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ClassroomAssignmentId { get; private set; } public string Name { get; private set; } = string.Empty; public string Description { get; private set; } = string.Empty; public decimal MaximumScore { get; private set; } public int SortOrder { get; private set; }
    public static ClassroomAssignmentRubricCriterion Create(Guid classroomAssignmentId, string? name, string? description, decimal maximumScore, int sortOrder)
    {
        var normalizedName = (name ?? string.Empty).Trim(); var normalizedDescription = (description ?? string.Empty).Trim();
        if (classroomAssignmentId == Guid.Empty || normalizedName.Length is < 1 or > 160 || maximumScore <= 0 || sortOrder < 1) throw new Common.DomainException("assignment_rubric.invalid", "The assignment rubric criterion is invalid.");
        if (normalizedDescription.Length > 1000) throw new Common.DomainException("assignment_rubric.description_too_long", "The rubric criterion description cannot exceed 1000 characters.");
        return new ClassroomAssignmentRubricCriterion { ClassroomAssignmentId = classroomAssignmentId, Name = normalizedName, Description = normalizedDescription, MaximumScore = maximumScore, SortOrder = sortOrder };
    }
}

public sealed class ClassroomAssignmentAttempt
{
    private ClassroomAssignmentAttempt() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ClassroomAssignmentId { get; private set; } public Guid StudentUserId { get; private set; } public int AttemptNumber { get; private set; } public string Answer { get; private set; } = string.Empty; public bool IsCorrect { get; private set; } public decimal Score { get; private set; } public string TeacherFeedback { get; private set; } = string.Empty; public Guid? FeedbackTeacherUserId { get; private set; } public DateTimeOffset? FeedbackUpdatedAtUtc { get; private set; } public DateTimeOffset SubmittedAtUtc { get; private set; } public byte[] RowVersion { get; private set; } = [];
    public static ClassroomAssignmentAttempt Create(Guid classroomAssignmentId, Guid studentUserId, int attemptNumber, string answer, bool isCorrect, DateTimeOffset submittedAtUtc, decimal? score = null)
    {
        var normalizedAnswer = NormalizeAnswer(answer);
        if (classroomAssignmentId == Guid.Empty || studentUserId == Guid.Empty || attemptNumber < 1 || normalizedAnswer.Length == 0) throw new Common.DomainException("assignment_attempt.invalid", "Assignment attempt is invalid.");
        var resolvedScore = score ?? (isCorrect ? 100m : 0m);
        if (resolvedScore < 0) throw new Common.DomainException("assignment_attempt.invalid_score", "Assignment attempt score cannot be negative.");
        return new ClassroomAssignmentAttempt { ClassroomAssignmentId = classroomAssignmentId, StudentUserId = studentUserId, AttemptNumber = attemptNumber, Answer = normalizedAnswer, IsCorrect = isCorrect, Score = resolvedScore, SubmittedAtUtc = submittedAtUtc };
    }
    public void UpdateTeacherFeedback(string? feedback, Guid teacherUserId, DateTimeOffset updatedAtUtc)
    {
        if (teacherUserId == Guid.Empty) throw new Common.DomainException("assignment_attempt.teacher_required", "Teacher is required.");
        var normalized = (feedback ?? string.Empty).Trim();
        if (normalized.Length > 2000) throw new Common.DomainException("assignment_attempt.feedback_too_long", "Teacher feedback cannot exceed 2000 characters.");
        TeacherFeedback = normalized;
        FeedbackTeacherUserId = teacherUserId;
        FeedbackUpdatedAtUtc = updatedAtUtc;
    }
    public void UpdateScore(decimal score)
    {
        if (score < 0) throw new Common.DomainException("assignment_attempt.invalid_score", "Assignment attempt score cannot be negative.");
        Score = score;
    }
    public void RecordReview(Guid teacherUserId, DateTimeOffset updatedAtUtc)
    {
        if (teacherUserId == Guid.Empty) throw new Common.DomainException("assignment_attempt.teacher_required", "Teacher is required.");
        FeedbackTeacherUserId = teacherUserId;
        FeedbackUpdatedAtUtc = updatedAtUtc;
    }
    public static string NormalizeAnswer(string? value) => new string((value ?? string.Empty).Trim().Where(c => !char.IsWhiteSpace(c)).ToArray()).ToLowerInvariant();
}

public sealed class ClassroomAssignmentAttemptRubricScore
{
    private ClassroomAssignmentAttemptRubricScore() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ClassroomAssignmentAttemptId { get; private set; } public Guid ClassroomAssignmentRubricCriterionId { get; private set; } public decimal Score { get; private set; } public string Feedback { get; private set; } = string.Empty; public Guid TeacherUserId { get; private set; } public DateTimeOffset UpdatedAtUtc { get; private set; }
    public static ClassroomAssignmentAttemptRubricScore Create(Guid attemptId, Guid criterionId, decimal score, string? feedback, Guid teacherUserId, DateTimeOffset updatedAtUtc)
    {
        var result = new ClassroomAssignmentAttemptRubricScore { ClassroomAssignmentAttemptId = attemptId, ClassroomAssignmentRubricCriterionId = criterionId };
        result.Update(score, feedback, teacherUserId, updatedAtUtc);
        return result;
    }
    public void Update(decimal score, string? feedback, Guid teacherUserId, DateTimeOffset updatedAtUtc)
    {
        var normalizedFeedback = (feedback ?? string.Empty).Trim();
        if (score < 0 || teacherUserId == Guid.Empty) throw new Common.DomainException("assignment_rubric_score.invalid", "The rubric assessment is invalid.");
        if (normalizedFeedback.Length > 1000) throw new Common.DomainException("assignment_rubric_score.feedback_too_long", "The rubric assessment feedback cannot exceed 1000 characters.");
        Score = score; Feedback = normalizedFeedback; TeacherUserId = teacherUserId; UpdatedAtUtc = updatedAtUtc;
    }
}
public sealed class ClassroomAssignmentProgress
{
    private ClassroomAssignmentProgress() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid ClassroomAssignmentId { get; private set; } public Guid StudentUserId { get; private set; } public string CurrentFen { get; private set; } = string.Empty; public string Moves { get; private set; } = string.Empty; public long Revision { get; private set; } public DateTimeOffset UpdatedAtUtc { get; private set; }
    public static ClassroomAssignmentProgress Start(Guid assignmentId, Guid studentId, string initialFen, DateTimeOffset now) => new() { ClassroomAssignmentId = assignmentId, StudentUserId = studentId, CurrentFen = initialFen, UpdatedAtUtc = now };
    public void ApplyMove(long expectedRevision, string fenAfter, string moves, DateTimeOffset now) { if (expectedRevision != Revision) throw new Common.DomainException("assignment_progress.conflict", "The exercise position has changed."); CurrentFen = string.IsNullOrWhiteSpace(fenAfter) ? throw new Common.DomainException("assignment_progress.invalid_fen", "The exercise position is invalid.") : fenAfter; Moves = moves; Revision++; UpdatedAtUtc = now; }
}

public sealed class UserNotification
{
    private UserNotification() { }
    public Guid Id { get; private set; } = Guid.NewGuid(); public Guid RecipientUserId { get; private set; } public string Type { get; private set; } = string.Empty; public string Title { get; private set; } = string.Empty; public string Body { get; private set; } = string.Empty; public string? TargetPath { get; private set; } public DateTimeOffset CreatedAtUtc { get; private set; } public DateTimeOffset? ReadAtUtc { get; private set; }
    /// <summary>Safe navigation projection for persisted historical data; it never rewrites the audit value.</summary>
    public string? PublicTargetPath => IsPublicTargetPath(TargetPath) ? TargetPath : null;
    public static UserNotification Create(Guid recipientUserId, string type, string title, string body, string? targetPath, DateTimeOffset now) { if (recipientUserId == Guid.Empty || string.IsNullOrWhiteSpace(type) || string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body)) throw new Common.DomainException("notification.invalid", "Notification is invalid."); return new UserNotification { RecipientUserId = recipientUserId, Type = type.Trim(), Title = title.Trim(), Body = body.Trim(), TargetPath = string.IsNullOrWhiteSpace(targetPath) ? null : targetPath.Trim(), CreatedAtUtc = now }; }
    public void MarkRead(DateTimeOffset now) => ReadAtUtc ??= now;

    private static bool IsPublicTargetPath(string? targetPath)
    {
        if (targetPath is "/academias" or "/pagos" or "/jugar") return true;
        const string classroomPrefix = "/academias/aula/";
        if (targetPath?.StartsWith(classroomPrefix, StringComparison.Ordinal) == true)
            return Guid.TryParseExact(targetPath[classroomPrefix.Length..], "D", out _);
        const string gamePrefix = "/jugar/partidas/";
        return targetPath?.StartsWith(gamePrefix, StringComparison.Ordinal) == true
            && Guid.TryParseExact(targetPath[gamePrefix.Length..], "D", out _);
    }
}

public sealed class NotificationOutboxMessage
{
    private NotificationOutboxMessage() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid UserNotificationId { get; private set; }
    public Guid RecipientUserId { get; private set; }
    public DateTimeOffset OccurredAtUtc { get; private set; }
    public DateTimeOffset? DeliveredAtUtc { get; private set; }
    public Guid? DispatchLeaseId { get; private set; }
    public DateTimeOffset? DispatchLeaseExpiresAtUtc { get; private set; }
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }
    public int AttemptCount { get; private set; }
    public string? LastError { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static NotificationOutboxMessage Create(UserNotification notification, DateTimeOffset occurredAtUtc)
    {
        if (notification is null || notification.RecipientUserId == Guid.Empty)
            throw new Common.DomainException("notification_outbox.invalid", "The notification outbox message is invalid.");
        return new NotificationOutboxMessage { UserNotificationId = notification.Id, RecipientUserId = notification.RecipientUserId, OccurredAtUtc = occurredAtUtc };
    }

    public bool TryAcquireDispatchLease(Guid leaseId, DateTimeOffset now, TimeSpan duration)
    {
        if (leaseId == Guid.Empty || duration <= TimeSpan.Zero) throw new Common.DomainException("notification_outbox.invalid_lease", "A valid dispatch lease is required.");
        if (DeliveredAtUtc is not null || (DispatchLeaseExpiresAtUtc is { } expiresAt && expiresAt > now) || (NextAttemptAtUtc is { } nextAttemptAt && nextAttemptAt > now)) return false;
        DispatchLeaseId = leaseId;
        DispatchLeaseExpiresAtUtc = now.Add(duration);
        return true;
    }

    public void MarkDelivered(Guid leaseId, DateTimeOffset deliveredAtUtc)
    {
        EnsureLeaseOwner(leaseId);
        DeliveredAtUtc = deliveredAtUtc;
        DispatchLeaseId = null;
        DispatchLeaseExpiresAtUtc = null;
        NextAttemptAtUtc = null;
        LastError = null;
    }

    public void MarkFailed(Guid leaseId, string? error, DateTimeOffset nextAttemptAtUtc)
    {
        EnsureLeaseOwner(leaseId);
        if (nextAttemptAtUtc <= OccurredAtUtc) throw new Common.DomainException("notification_outbox.invalid_retry", "A future retry time is required.");
        AttemptCount++;
        DispatchLeaseId = null;
        DispatchLeaseExpiresAtUtc = null;
        NextAttemptAtUtc = nextAttemptAtUtc;
        var normalized = (error ?? "Delivery failed.").Trim();
        LastError = normalized[..Math.Min(normalized.Length, 1000)];
    }

    private void EnsureLeaseOwner(Guid leaseId)
    {
        if (leaseId == Guid.Empty || DispatchLeaseId != leaseId) throw new Common.DomainException("notification_outbox.lease_lost", "The dispatch lease is not owned by this worker.");
    }
}
