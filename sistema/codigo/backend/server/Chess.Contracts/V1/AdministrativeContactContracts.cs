namespace Chess.Contracts.V1;

public sealed record AdministrativeContactDto(Guid Id, string FirstName, string LastName, string MobilePhone, string? Email, bool IsActive, bool IsPreferred, DateTimeOffset CreatedAtUtc, DateTimeOffset UpdatedAtUtc);
public sealed record AcademySystemContactDto(string Name, string MobilePhone, string? Email);
public sealed record SaveAdministrativeContactRequest(string FirstName, string LastName, string MobilePhone, string? Email, bool IsActive = true, bool IsPreferred = false);
