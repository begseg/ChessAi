using Chess.Domain.Backoffice;
using Chess.Domain.BoardAppearance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

internal sealed class BoardThemeConfiguration : IEntityTypeConfiguration<BoardTheme>
{
    public void Configure(EntityTypeBuilder<BoardTheme> builder)
    {
        builder.ToTable("BoardThemes", "board"); builder.HasKey(x => x.Id); builder.HasIndex(x => x.Code).IsUnique(); builder.HasIndex(x => new { x.Status, x.SortOrder });
        builder.Property(x => x.Code).HasMaxLength(80); builder.Property(x => x.Name).HasMaxLength(160); builder.Property(x => x.Description).HasMaxLength(2000); builder.Property(x => x.BackgroundImagePath).HasMaxLength(1000); builder.Property(x => x.LightSquareColor).HasMaxLength(20); builder.Property(x => x.DarkSquareColor).HasMaxLength(20); builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasData(BoardAppearanceSeed.BoardThemes);
    }
}

internal sealed class PieceCollectionConfiguration : IEntityTypeConfiguration<PieceCollection>
{
    public void Configure(EntityTypeBuilder<PieceCollection> builder)
    {
        builder.ToTable("PieceCollections", "board"); builder.HasKey(x => x.Id); builder.HasIndex(x => x.Code).IsUnique(); builder.HasIndex(x => new { x.Status, x.SortOrder });
        builder.Property(x => x.Code).HasMaxLength(80); builder.Property(x => x.Name).HasMaxLength(160); builder.Property(x => x.Description).HasMaxLength(2000); builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasData(BoardAppearanceSeed.PieceCollections);
    }
}

internal sealed class PieceVariantConfiguration : IEntityTypeConfiguration<PieceVariant>
{
    public void Configure(EntityTypeBuilder<PieceVariant> builder)
    {
        builder.ToTable("PieceVariants", "board"); builder.HasKey(x => x.Id); builder.HasIndex(x => new { x.PieceCollectionId, x.Code }).IsUnique(); builder.HasIndex(x => new { x.PieceCollectionId, x.Status, x.SortOrder });
        builder.Property(x => x.Code).HasMaxLength(80); builder.Property(x => x.Name).HasMaxLength(160); builder.Property(x => x.Description).HasMaxLength(2000); builder.Property(x => x.CssFilter).HasMaxLength(500); builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20); builder.HasOne<PieceCollection>().WithMany().HasForeignKey(x => x.PieceCollectionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasData(BoardAppearanceSeed.PieceVariants);
    }
}

internal sealed class PieceAssetConfiguration : IEntityTypeConfiguration<PieceAsset>
{
    public void Configure(EntityTypeBuilder<PieceAsset> builder)
    {
        builder.ToTable("PieceAssets", "board"); builder.HasKey(x => x.Id); builder.HasIndex(x => new { x.PieceVariantId, x.Color, x.Piece }).IsUnique(); builder.Property(x => x.Color).HasMaxLength(10); builder.Property(x => x.Piece).HasMaxLength(10); builder.Property(x => x.ImagePath).HasMaxLength(1000); builder.HasOne<PieceVariant>().WithMany().HasForeignKey(x => x.PieceVariantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasData(BoardAppearanceSeed.PieceAssets);
    }
}

internal sealed class BoardBorderThemeConfiguration : IEntityTypeConfiguration<BoardBorderTheme>
{
    public void Configure(EntityTypeBuilder<BoardBorderTheme> builder)
    {
        builder.ToTable("BoardBorderThemes", "board"); builder.HasKey(x => x.Id); builder.HasIndex(x => x.Code).IsUnique(); builder.HasIndex(x => new { x.Status, x.SortOrder }); builder.Property(x => x.Code).HasMaxLength(80); builder.Property(x => x.Name).HasMaxLength(160); builder.Property(x => x.ImagePath).HasMaxLength(1000); builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20); builder.HasData(BoardAppearanceSeed.Borders);
    }
}

internal static class BoardAppearanceSeed
{
    private static readonly string[] PieceNames = ["Pawn", "Knight", "Bishop", "Rook", "Queen", "King"];
    private static readonly string[] PieceColors = ["White", "Black"];
    internal static readonly Guid ClassicCollectionId = Guid.Parse("a1000000-0000-0000-0000-000000000001");
    internal static readonly object[] BoardThemes = [
        new { Id = Guid.Parse("a0000000-0000-0000-0000-000000000001"), Code = "CLASSIC", Name = "Clásico", Description = "Tablero estándar", BackgroundImagePath = (string?)null, LightSquareColor = "#f0d9b5", DarkSquareColor = "#b58863", SortOrder = 1, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a0000000-0000-0000-0000-000000000002"), Code = "GRASS", Name = "Césped", Description = "Tema verde", BackgroundImagePath = "/assets/chess/boards/Grass/Bg/GrassBoard.webp", LightSquareColor = "#eeeed2", DarkSquareColor = "#769656", SortOrder = 2, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a0000000-0000-0000-0000-000000000003"), Code = "SAND", Name = "Arena", Description = "Tema arena", BackgroundImagePath = "/assets/chess/boards/Sand/Bg/SandBoard.jpg", LightSquareColor = "#f0d9b5", DarkSquareColor = "#c99b68", SortOrder = 3, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a0000000-0000-0000-0000-000000000004"), Code = "SNOW", Name = "Nieve", Description = "Tema nieve", BackgroundImagePath = "/assets/chess/boards/Snow/Bg/snow1.jpg", LightSquareColor = "#f2f6f8", DarkSquareColor = "#8ca4af", SortOrder = 4, Status = PublicationStatus.Active }];
    internal static readonly object[] PieceCollections = [new { Id = ClassicCollectionId, Code = "STANDARD", Name = "Piezas estándar", Description = "Colección inicial de ChessFace", SortOrder = 1, Status = PublicationStatus.Active }];
    internal static readonly object[] PieceVariants = [
        new { Id = Guid.Parse("a2000000-0000-0000-0000-000000000001"), PieceCollectionId = ClassicCollectionId, Code = "CLASSIC", Name = "Clásicas", Description = "Piezas estándar", CssFilter = string.Empty, SortOrder = 1, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a2000000-0000-0000-0000-000000000002"), PieceCollectionId = ClassicCollectionId, Code = "CLASSIC2", Name = "Clásicas 2", Description = "Variante clásica", CssFilter = string.Empty, SortOrder = 2, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a2000000-0000-0000-0000-000000000003"), PieceCollectionId = ClassicCollectionId, Code = "CLASSIC3", Name = "Clásicas 3", Description = "Variante clásica", CssFilter = string.Empty, SortOrder = 3, Status = PublicationStatus.Active }];
    internal static readonly object[] PieceAssets = VariantAssets("a2000000-0000-0000-0000-000000000002", "classic2", "a4000000-0000-0000-0000-")
        .Concat(VariantAssets("a2000000-0000-0000-0000-000000000003", "classic3", "a5000000-0000-0000-0000-"))
        .ToArray();
    internal static readonly object[] Borders = [
        new { Id = Guid.Parse("a3000000-0000-0000-0000-000000000001"), Code = "NONE", Name = "Sin borde", ImagePath = (string?)null, SortOrder = 1, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a3000000-0000-0000-0000-000000000002"), Code = "FOREST", Name = "Bosque", ImagePath = "/assets/chess/borders/Forest/bg/forest1.png", SortOrder = 2, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a3000000-0000-0000-0000-000000000003"), Code = "ICE", Name = "Hielo", ImagePath = "/assets/chess/borders/Ice/bg/ice1.png", SortOrder = 3, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a3000000-0000-0000-0000-000000000004"), Code = "DESERT", Name = "Desierto", ImagePath = "/assets/chess/borders/Desert/bg/desert1.png", SortOrder = 4, Status = PublicationStatus.Active },
        new { Id = Guid.Parse("a3000000-0000-0000-0000-000000000005"), Code = "MOUNTAINS", Name = "Montañas", ImagePath = "/assets/chess/borders/Mountains/Bg/BorderMountains.png", SortOrder = 5, Status = PublicationStatus.Active }];
    private static IEnumerable<object> VariantAssets(string variantId, string directory, string idPrefix)
    {
        return PieceColors.SelectMany((color, colorIndex) => PieceNames.Select((piece, pieceIndex) => (object)new { Id = Guid.Parse($"{idPrefix}{colorIndex + 1:D4}{pieceIndex + 1:D8}"), PieceVariantId = Guid.Parse(variantId), Color = color, Piece = piece, ImagePath = $"/assets/chess/pieces/{directory}/{color.ToLowerInvariant()}/{piece}/{piece}.png" }));
    }
}
