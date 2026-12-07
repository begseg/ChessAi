using Chess.Domain.Backoffice;
using Chess.Domain.BoardAppearance;
using Chess.Domain.Common;
using Chess.Domain.Identity;

namespace Chess.Domain.Tests;

public sealed class BoardAppearanceTests
{
    [Fact]
    public void BoardThemeRequiresHexColorsAndAValidOrder()
    {
        Assert.Throws<DomainException>(() => BoardTheme.Create("CLASSIC", "Clásico", null, null, "white", "#123456", 0, PublicationStatus.Active));
        Assert.Throws<DomainException>(() => BoardTheme.Create("CLASSIC", "Clásico", null, null, "#ffffff", "#123456", -1, PublicationStatus.Active));
    }

    [Fact]
    public void PieceAssetHasAStableVariantAndChessIdentity()
    {
        var variantId = Guid.NewGuid();
        var asset = PieceAsset.Create(variantId, "White", "Knight", "/assets/pieces/classic/white-knight.svg");

        Assert.Equal(variantId, asset.PieceVariantId);
        Assert.Equal("Knight", asset.Piece);
        Assert.Throws<DomainException>(() => PieceAsset.Create(variantId, "Green", "Knight", "/x.svg"));
    }

    [Fact]
    public void PieceVariantPreservesLegacyCssFilterAndRejectsInjectedDeclarations()
    {
        var collectionId = Guid.NewGuid();
        var variant = PieceVariant.Create(collectionId, "BLUE", "Azul", null, "invert(1) hue-rotate(185deg)", 10, PublicationStatus.Active);

        Assert.Equal("invert(1) hue-rotate(185deg)", variant.CssFilter);
        Assert.Throws<DomainException>(() => PieceVariant.Create(collectionId, "BAD", "Inválido", null, "invert(1); background:red", 10, PublicationStatus.Active));
    }

    [Fact]
    public void AppearancePreferencesKeepBoundsAndExplicitDefaults()
    {
        var preference = UserPreference.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);
        preference.UpdateAppearance(null, null, null, null, .85m, BoardCoordinatePreference.None, true, false, DateTimeOffset.UtcNow);

        Assert.Equal(.85m, preference.PieceSize);
        Assert.Equal(BoardCoordinatePreference.None, preference.BoardCoordinates);
        Assert.True(preference.AutoQueenPromotion);
        Assert.Throws<DomainException>(() => preference.UpdateAppearance(null, null, null, null, 1.6m, BoardCoordinatePreference.Outer, false, true, DateTimeOffset.UtcNow));
    }
}
