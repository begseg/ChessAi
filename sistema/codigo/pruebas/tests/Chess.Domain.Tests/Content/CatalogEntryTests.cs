using Chess.Domain.Common;
using Chess.Domain.Content;

namespace Chess.Domain.Tests.Content;

public sealed class CatalogEntryTests
{
    [Fact]
    public void Creates_a_configurable_catalog_entry()
    {
        var entry = CatalogEntry.Create(CatalogKind.Bot, Guid.NewGuid(), "rook-01", "Rook", "Bot de práctica", 3, "{\"rating\":1200}", DateTimeOffset.UtcNow);

        Assert.Equal(CatalogKind.Bot, entry.Kind);
        Assert.Equal("rook-01", entry.Code);
        Assert.Equal("{\"rating\":1200}", entry.ConfigurationJson);
        Assert.Equal(CatalogStatus.Active, entry.Status);
    }

    [Fact]
    public void Rejects_invalid_configuration_json()
    {
        var error = Assert.Throws<DomainException>(() => CatalogEntry.Create(CatalogKind.Puzzle, Guid.NewGuid(), "puzzle-01", "Mate en uno", null, 0, "{invalid", DateTimeOffset.UtcNow));

        Assert.Equal("content.invalid_configuration", error.Code);
    }

    [Fact]
    public void Update_can_deactivate_an_entry()
    {
        var entry = CatalogEntry.Create(CatalogKind.Study, null, "opening", "Aperturas", null, 0, null, DateTimeOffset.UtcNow);

        entry.Update(null, "opening", "Aperturas", "Actualizado", 2, CatalogStatus.Inactive, "{}", DateTimeOffset.UtcNow);

        Assert.Equal(CatalogStatus.Inactive, entry.Status);
        Assert.Equal(2, entry.SortOrder);
    }
}
