using Chess.Domain.Identity;

namespace Chess.Domain.Tests.Identity;

public sealed class UserAccountTests
{
    [Fact]
    public void Retired_development_administrator_is_projected_as_architect()
    {
        Assert.Equal(SystemRole.Architect, SystemRoleCompatibility.Normalize(SystemRole.DeveloperAdministrator));
        Assert.Equal("Architect", SystemRoleCompatibility.CanonicalName(SystemRole.DeveloperAdministrator));
        Assert.True(SystemRoleCompatibility.IsRetired(SystemRole.DeveloperAdministrator));
    }

    [Fact]
    public void Create_NormalizesIdentityAndAssignsBaseBusinessRoles()
    {
        var now = DateTimeOffset.Parse("2026-10-31T12:00:00-05:00", System.Globalization.CultureInfo.InvariantCulture);

        var user = UserAccount.Create(" Player@Example.COM ", "  Player One ", now);

        Assert.Equal("player@example.com", user.Email);
        Assert.Equal("PLAYER@EXAMPLE.COM", user.NormalizedEmail);
        Assert.Equal("Player One", user.DisplayName);
        Assert.Equal(32, user.UserName.Length);
        Assert.Contains(user.Roles, role => role.Role == SystemRole.Player);
        Assert.Contains(user.Roles, role => role.Role == SystemRole.General);
    }

    [Fact]
    public void Create_WithUserNameAndTerms_PersistsNormalizedIdentityConsent()
    {
        var acceptedAt = DateTimeOffset.Parse("2026-11-08T12:00:00-05:00", System.Globalization.CultureInfo.InvariantCulture);
        var user = UserAccount.Create("player@example.com", "Player", acceptedAt, " Player.One ");

        user.AcceptTerms("chessface-2026-11", acceptedAt);

        Assert.Equal("Player.One", user.UserName);
        Assert.Equal("PLAYER.ONE", user.NormalizedUserName);
        Assert.Equal("chessface-2026-11", user.TermsVersion);
        Assert.Equal(acceptedAt, user.TermsAcceptedAtUtc);
    }

    [Fact]
    public void AddRole_IsIdempotent()
    {
        var now = DateTimeOffset.UtcNow;
        var user = UserAccount.Create("player@example.com", "Player", now);

        user.AddRole(SystemRole.Teacher, now);
        user.AddRole(SystemRole.Teacher, now);

        Assert.Single(user.Roles, role => role.Role == SystemRole.Teacher);
    }

    [Fact]
    public void SetPasswordHash_ChangesTheHashAndAuditTimestamp()
    {
        var createdAt = DateTimeOffset.Parse("2026-10-31T12:00:00-05:00", System.Globalization.CultureInfo.InvariantCulture);
        var changedAt = createdAt.AddMinutes(5);
        var user = UserAccount.Create("player@example.com", "Player", createdAt);

        user.SetPasswordHash("new-hash", changedAt);

        Assert.Equal("new-hash", user.PasswordHash);
        Assert.Equal(changedAt, user.UpdatedAtUtc);
        Assert.Equal(1, user.SessionVersion);
    }

    [Fact]
    public void TournamentParticipant_Create_ActivatesAUniquePlayerLink()
    {
        var participant = Chess.Domain.Backoffice.TournamentParticipant.Create(Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(Chess.Domain.Backoffice.PublicationStatus.Active, participant.Status);
        Assert.NotEqual(Guid.Empty, participant.TournamentId);
        Assert.NotEqual(Guid.Empty, participant.UserId);
    }

    [Fact]
    public void UpdateProfile_NormalizesLegacyPersonalFields()
    {
        var user = UserAccount.Create("player@example.com", "Player", DateTimeOffset.UtcNow);
        var countryId = Guid.NewGuid();
        user.UpdateProfile("  New Player  ", "  Juan ", " Pérez  ", countryId, "dni", "12345678", "51999888777", DateTimeOffset.UtcNow);
        Assert.Equal("New Player", user.DisplayName);
        Assert.Equal("Juan", user.FirstName);
        Assert.Equal("Pérez", user.LastName);
        Assert.Equal(countryId, user.CountryId);
        Assert.Equal("DNI", user.DocumentType);
        Assert.Equal("12345678", user.DocumentNumber);
        Assert.Equal("51999888777", user.PhoneNumber);
        Assert.Null(user.AvatarUrl);
    }

    [Fact]
    public void UpdateProfile_RejectsMissingOrIncompatibleRequiredData()
    {
        var user = UserAccount.Create("player@example.com", "Player", DateTimeOffset.UtcNow);
        var now = DateTimeOffset.UtcNow;

        Assert.Throws<Chess.Domain.Common.DomainException>(() => user.UpdateProfile("Player", "Juan3", "Pérez", Guid.NewGuid(), "DNI", "12345678", "999888777", now));
        Assert.Throws<Chess.Domain.Common.DomainException>(() => user.UpdateProfile("Player", "Juan", "Pérez", null, "DNI", "12345678", "999888777", now));
        Assert.Throws<Chess.Domain.Common.DomainException>(() => user.UpdateProfile("Player", "Juan", "Pérez", Guid.NewGuid(), "DNI", "1234ABCD", "999888777", now));
        Assert.Throws<Chess.Domain.Common.DomainException>(() => user.UpdateProfile("Player", "Juan", "Pérez", Guid.NewGuid(), "DNI", "12345678", "teléfono", now));
    }

    [Fact]
    public void SetManagedAvatar_AllowsOnlyTheOwnerManagedAvatarPath()
    {
        var user = UserAccount.Create("player@example.com", "Player", DateTimeOffset.UtcNow);
        user.SetManagedAvatar($"/uploads/avatars/{user.Id:N}/avatar.webp", DateTimeOffset.UtcNow);
        Assert.Equal($"/uploads/avatars/{user.Id:N}/avatar.webp", user.AvatarUrl);
        Assert.Equal(user.AvatarUrl, user.PublicAvatarUrl);
        Assert.Throws<Chess.Domain.Common.DomainException>(() => user.SetManagedAvatar($"/uploads/avatars/{Guid.NewGuid():N}/avatar.webp", DateTimeOffset.UtcNow));
        Assert.Throws<Chess.Domain.Common.DomainException>(() => user.SetManagedAvatar("https://cdn.example/avatar.png", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Enrollment_Cancel_PreservesTheRecordAsCancelled()
    {
        var enrollment = Chess.Domain.Academy.Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0, 2, DateTimeOffset.UtcNow);
        enrollment.Cancel();
        Assert.Equal(Chess.Domain.Academy.EnrollmentStatus.Cancelled, enrollment.Status);
    }

    [Fact]
    public void Enrollment_StaffLifecycle_SuspendsResumesAndCompletesOnlyAnActiveEnrollment()
    {
        var enrollment = Chess.Domain.Academy.Enrollment.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 0, 2, DateTimeOffset.UtcNow);
        enrollment.Suspend();
        Assert.Equal(Chess.Domain.Academy.EnrollmentStatus.Suspended, enrollment.Status);
        enrollment.Resume();
        enrollment.Complete();
        Assert.Equal(Chess.Domain.Academy.EnrollmentStatus.Completed, enrollment.Status);
        Assert.Throws<Chess.Domain.Common.DomainException>(() => enrollment.Resume());
    }
}
