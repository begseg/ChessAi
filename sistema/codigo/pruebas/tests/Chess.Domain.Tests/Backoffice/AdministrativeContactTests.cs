using Chess.Domain.Backoffice;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Backoffice;

public sealed class AdministrativeContactTests
{
    [Fact]
    public void Preserves_the_legacy_contact_fields_and_validates_mobile_phone()
    {
        var contact = AdministrativeContact.Create("Ana", "Pérez", "999111222", "ana@example.test", true, false, DateTimeOffset.UtcNow);

        Assert.Equal("Ana", contact.FirstName);
        Assert.Equal("Pérez", contact.LastName);
        Assert.True(contact.IsActive);
        Assert.Throws<DomainException>(() => contact.Update("Ana", "Pérez", "999-111", null, true, false, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Preferred_contact_must_remain_active()
    {
        var contact = AdministrativeContact.Create("Ana", "Pérez", "999111222", null, false, true, DateTimeOffset.UtcNow);

        Assert.False(contact.IsPreferred);
        Assert.Throws<DomainException>(() => contact.SetPreferred(DateTimeOffset.UtcNow));

        contact.Update("Ana", "Pérez", "999111222", null, true, false, DateTimeOffset.UtcNow);
        contact.SetPreferred(DateTimeOffset.UtcNow);
        Assert.True(contact.IsPreferred);
    }
}
