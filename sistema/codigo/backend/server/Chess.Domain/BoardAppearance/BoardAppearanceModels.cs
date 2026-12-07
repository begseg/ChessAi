using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using System.Diagnostics.CodeAnalysis;

namespace Chess.Domain.BoardAppearance;

public sealed class BoardTheme
{
    private BoardTheme() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? BackgroundImagePath { get; private set; }
    public string LightSquareColor { get; private set; } = "#f0d9b5";
    public string DarkSquareColor { get; private set; } = "#b58863";
    public int SortOrder { get; private set; }
    public PublicationStatus Status { get; private set; }
    public static BoardTheme Create(string code, string name, string? description, string? backgroundImagePath, string lightSquareColor, string darkSquareColor, int sortOrder, PublicationStatus status) => new BoardTheme().Apply(code, name, description, backgroundImagePath, lightSquareColor, darkSquareColor, sortOrder, status);
    public void Update(string code, string name, string? description, string? backgroundImagePath, string lightSquareColor, string darkSquareColor, int sortOrder, PublicationStatus status) => Apply(code, name, description, backgroundImagePath, lightSquareColor, darkSquareColor, sortOrder, status);
    private BoardTheme Apply(string code, string name, string? description, string? backgroundImagePath, string lightSquareColor, string darkSquareColor, int sortOrder, PublicationStatus status)
    {
        if (sortOrder < 0 || !IsColor(lightSquareColor) || !IsColor(darkSquareColor)) throw new DomainException("board.invalid_theme", "Board theme configuration is invalid.");
        Code = Required(code, 80); Name = Required(name, 160); Description = (description ?? string.Empty).Trim(); BackgroundImagePath = Optional(backgroundImagePath, 1000); LightSquareColor = lightSquareColor.Trim(); DarkSquareColor = darkSquareColor.Trim(); SortOrder = sortOrder; Status = status; return this;
    }
    private static bool IsColor(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim();
        return normalized.Equals("transparent", StringComparison.OrdinalIgnoreCase)
            || (normalized[0] == '#' && normalized.Length is 4 or 5 or 7 or 9);
    }
    internal static string Required(string? value, int max) => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= max ? value.Trim() : throw new DomainException("board.invalid_field", "Board appearance field is invalid.");
    internal static string? Optional(string? value, int max) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().Length <= max ? value.Trim() : throw new DomainException("board.invalid_field", "Board appearance field is invalid.");
}

[SuppressMessage("Naming", "CA1711:Identifiers should not have incorrect suffix", Justification = "Collection is the established functional name from the legacy domain and user-facing catalog.")]
public sealed class PieceCollection
{
    private PieceCollection() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public PublicationStatus Status { get; private set; }
    public static PieceCollection Create(string code, string name, string? description, int sortOrder, PublicationStatus status) => new PieceCollection().Apply(code, name, description, sortOrder, status);
    public void Update(string code, string name, string? description, int sortOrder, PublicationStatus status) => Apply(code, name, description, sortOrder, status);
    private PieceCollection Apply(string code, string name, string? description, int sortOrder, PublicationStatus status) { if (sortOrder < 0) throw new DomainException("board.invalid_sort_order", "Sort order cannot be negative."); Code = BoardTheme.Required(code, 80); Name = BoardTheme.Required(name, 160); Description = (description ?? string.Empty).Trim(); SortOrder = sortOrder; Status = status; return this; }
}

public sealed class PieceVariant
{
    private PieceVariant() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PieceCollectionId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string CssFilter { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public PublicationStatus Status { get; private set; }
    public static PieceVariant Create(Guid collectionId, string code, string name, string? description, string? cssFilter, int sortOrder, PublicationStatus status) => new PieceVariant().Apply(collectionId, code, name, description, cssFilter, sortOrder, status);
    public void Update(string code, string name, string? description, string? cssFilter, int sortOrder, PublicationStatus status) => Apply(PieceCollectionId, code, name, description, cssFilter, sortOrder, status);
    private PieceVariant Apply(Guid collectionId, string code, string name, string? description, string? cssFilter, int sortOrder, PublicationStatus status)
    {
        if (collectionId == Guid.Empty || sortOrder < 0) throw new DomainException("board.invalid_variant", "Piece variant is invalid.");
        var normalizedFilter = (cssFilter ?? string.Empty).Trim();
        if (normalizedFilter.Length > 500 || normalizedFilter.IndexOfAny([';', '{', '}', '<', '>']) >= 0)
            throw new DomainException("board.invalid_piece_filter", "Piece filter is invalid.");
        PieceCollectionId = collectionId;
        Code = BoardTheme.Required(code, 80);
        Name = BoardTheme.Required(name, 160);
        Description = (description ?? string.Empty).Trim();
        CssFilter = normalizedFilter;
        SortOrder = sortOrder;
        Status = status;
        return this;
    }
}

public sealed class PieceAsset
{
    private PieceAsset() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid PieceVariantId { get; private set; }
    public string Color { get; private set; } = string.Empty;
    public string Piece { get; private set; } = string.Empty;
    public string ImagePath { get; private set; } = string.Empty;
    public static PieceAsset Create(Guid variantId, string color, string piece, string imagePath) => new PieceAsset().Apply(variantId, color, piece, imagePath);
    public void Update(string imagePath) => Apply(PieceVariantId, Color, Piece, imagePath);
    private PieceAsset Apply(Guid variantId, string color, string piece, string imagePath) { if (variantId == Guid.Empty || color is not ("White" or "Black") || piece is not ("Pawn" or "Knight" or "Bishop" or "Rook" or "Queen" or "King")) throw new DomainException("board.invalid_piece", "Piece asset is invalid."); PieceVariantId = variantId; Color = color; Piece = piece; ImagePath = BoardTheme.Required(imagePath, 1000); return this; }
}

public sealed class BoardBorderTheme
{
    private BoardBorderTheme() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? ImagePath { get; private set; }
    public int SortOrder { get; private set; }
    public PublicationStatus Status { get; private set; }
    public static BoardBorderTheme Create(string code, string name, string? imagePath, int sortOrder, PublicationStatus status) => new BoardBorderTheme().Apply(code, name, imagePath, sortOrder, status);
    public void Update(string code, string name, string? imagePath, int sortOrder, PublicationStatus status) => Apply(code, name, imagePath, sortOrder, status);
    private BoardBorderTheme Apply(string code, string name, string? imagePath, int sortOrder, PublicationStatus status) { if (sortOrder < 0) throw new DomainException("board.invalid_border", "Board border is invalid."); Code = BoardTheme.Required(code, 80); Name = BoardTheme.Required(name, 160); ImagePath = BoardTheme.Optional(imagePath, 1000); SortOrder = sortOrder; Status = status; return this; }
}
