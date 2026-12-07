namespace Chess.Contracts.V1;

public sealed record BoardThemeDto(Guid Id, string Code, string Name, string Description, string? BackgroundImagePath, string LightSquareColor, string DarkSquareColor, int SortOrder, string Status);
public sealed record PieceCollectionDto(Guid Id, string Code, string Name, string Description, int SortOrder, string Status);
public sealed record PieceVariantDto(Guid Id, Guid PieceCollectionId, string Code, string Name, string Description, string CssFilter, int SortOrder, string Status);
public sealed record PieceAssetDto(Guid Id, Guid PieceVariantId, string Color, string Piece, string ImagePath);
public sealed record BoardBorderThemeDto(Guid Id, string Code, string Name, string? ImagePath, int SortOrder, string Status);
public sealed record ManagedAppearanceImageDto(string Path);
public sealed record BoardAppearanceCatalogDto(IReadOnlyCollection<BoardThemeDto> BoardThemes, IReadOnlyCollection<PieceCollectionDto> PieceCollections, IReadOnlyCollection<PieceVariantDto> PieceVariants, IReadOnlyCollection<PieceAssetDto> PieceAssets, IReadOnlyCollection<BoardBorderThemeDto> BoardBorders);

public sealed record SaveBoardThemeRequest(string Code, string Name, string? Description, string? BackgroundImagePath, string LightSquareColor, string DarkSquareColor, int SortOrder, string Status);
public sealed record SavePieceCollectionRequest(string Code, string Name, string? Description, int SortOrder, string Status);
public sealed record SavePieceVariantRequest(Guid PieceCollectionId, string Code, string Name, string? Description, string? CssFilter, int SortOrder, string Status);
public sealed record SavePieceAssetRequest(Guid PieceVariantId, string Color, string Piece, string ImagePath);
public sealed record SaveBoardBorderThemeRequest(string Code, string Name, string? ImagePath, int SortOrder, string Status);
