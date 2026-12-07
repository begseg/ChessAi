using Chess.Domain.Common;

namespace Chess.Domain.Backoffice;

public sealed class AdministrativeContact
{
    private AdministrativeContact() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string MobilePhone { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public bool IsActive { get; private set; }
    /// <summary>
    /// The single active contact projected as ChessFace's public contact for academies.
    /// It is deliberately global: legacy ADMContacto is not a child of ACAAcademia.
    /// </summary>
    public bool IsPreferred { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public static AdministrativeContact Create(string firstName, string lastName, string mobilePhone, string? email, bool isActive, bool isPreferred, DateTimeOffset now)
    {
        var item = new AdministrativeContact { CreatedAtUtc = now };
        item.Update(firstName, lastName, mobilePhone, email, isActive, isPreferred, now); return item;
    }
    public void Update(string firstName, string lastName, string mobilePhone, string? email, bool isActive, bool isPreferred, DateTimeOffset now)
    {
        FirstName = ManagedEntity.Required(firstName, 120); LastName = ManagedEntity.Required(lastName, 120);
        var phone = (mobilePhone ?? string.Empty).Trim(); if (phone.Length == 0 || phone.Length > 50 || phone.Any(c => !char.IsDigit(c))) throw new DomainException("contact.invalid_mobile", "Mobile phone must contain only digits.");
        var normalizedEmail = string.IsNullOrWhiteSpace(email) ? null : email.Trim(); if (normalizedEmail is not null && (normalizedEmail.Length > 254 || !normalizedEmail.Contains('@'))) throw new DomainException("contact.invalid_email", "Email is invalid.");
        MobilePhone = phone; Email = normalizedEmail; IsActive = isActive; IsPreferred = isActive && isPreferred; UpdatedAtUtc = now;
    }

    public void ClearPreferred(DateTimeOffset now) { IsPreferred = false; UpdatedAtUtc = now; }
    public void SetPreferred(DateTimeOffset now)
    {
        if (!IsActive) throw new DomainException("contact.inactive_preferred", "Only an active contact can be preferred.");
        IsPreferred = true;
        UpdatedAtUtc = now;
    }
}
