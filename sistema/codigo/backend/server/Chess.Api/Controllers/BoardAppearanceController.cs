using Chess.Contracts.V1;
using Chess.Api.Infrastructure;
using Chess.Domain.Backoffice;
using Chess.Domain.BoardAppearance;
using Chess.Domain.Common;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController]
[Route("api/v1/appearance")]
public sealed class BoardAppearanceController(ChessDbContext db, IWebHostEnvironment environment) : ControllerBase
{
    private const long MaximumImageBytes = 5 * 1024 * 1024;
    [AllowAnonymous, HttpGet]
    public async Task<BoardAppearanceCatalogDto> Catalog(CancellationToken ct) => await BuildCatalog(db, false, ct);

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpGet("admin")]
    public async Task<BoardAppearanceCatalogDto> AdminCatalog(CancellationToken ct) => await BuildCatalog(db, true, ct);

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPost("board-themes")]
    public async Task<BoardThemeDto> CreateTheme(SaveBoardThemeRequest request, CancellationToken ct)
    { EnsureLocalAppearancePath(request.BackgroundImagePath); var item = BoardTheme.Create(request.Code, request.Name, request.Description, request.BackgroundImagePath, request.LightSquareColor, request.DarkSquareColor, request.SortOrder, Status(request.Status)); db.BoardThemes.Add(item); await db.SaveChangesAsync(ct); return Theme(item); }
    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPut("board-themes/{id:guid}")]
    public async Task<BoardThemeDto> UpdateTheme(Guid id, SaveBoardThemeRequest request, CancellationToken ct)
    { EnsureLocalAppearancePath(request.BackgroundImagePath); var item = await db.BoardThemes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException(); var previousImage = item.BackgroundImagePath; item.Update(request.Code, request.Name, request.Description, request.BackgroundImagePath, request.LightSquareColor, request.DarkSquareColor, request.SortOrder, Status(request.Status)); await db.SaveChangesAsync(ct); await DeleteUnreferencedManagedMediaAsync(previousImage, ct); return Theme(item); }

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPost("piece-collections")]
    public async Task<PieceCollectionDto> CreateCollection(SavePieceCollectionRequest request, CancellationToken ct)
    { var item = PieceCollection.Create(request.Code, request.Name, request.Description, request.SortOrder, Status(request.Status)); db.PieceCollections.Add(item); await db.SaveChangesAsync(ct); return Collection(item); }
    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPut("piece-collections/{id:guid}")]
    public async Task<PieceCollectionDto> UpdateCollection(Guid id, SavePieceCollectionRequest request, CancellationToken ct)
    { var item = await db.PieceCollections.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException(); var status = Status(request.Status); if (status != PublicationStatus.Active && await db.PieceVariants.AnyAsync(x => x.PieceCollectionId == id && x.Status == PublicationStatus.Active, ct)) throw new DomainException("board.collection_has_active_variants", "Deactivate the active variants before deactivating their collection."); item.Update(request.Code, request.Name, request.Description, request.SortOrder, status); await db.SaveChangesAsync(ct); return Collection(item); }

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPost("piece-variants")]
    public async Task<PieceVariantDto> CreateVariant(SavePieceVariantRequest request, CancellationToken ct)
    { var status = Status(request.Status); var parent = await db.PieceCollections.SingleOrDefaultAsync(x => x.Id == request.PieceCollectionId, ct) ?? throw new KeyNotFoundException(); if (status == PublicationStatus.Active && parent.Status != PublicationStatus.Active) throw new DomainException("board.parent_inactive", "An active variant requires an active collection."); var item = PieceVariant.Create(request.PieceCollectionId, request.Code, request.Name, request.Description, request.CssFilter, request.SortOrder, status); db.PieceVariants.Add(item); await db.SaveChangesAsync(ct); return Variant(item); }
    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPut("piece-variants/{id:guid}")]
    public async Task<PieceVariantDto> UpdateVariant(Guid id, SavePieceVariantRequest request, CancellationToken ct)
    { var item = await db.PieceVariants.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException(); if (item.PieceCollectionId != request.PieceCollectionId) throw new InvalidOperationException("Move the variant through a dedicated relationship operation."); var status = Status(request.Status); if (status == PublicationStatus.Active && !await db.PieceCollections.AnyAsync(x => x.Id == item.PieceCollectionId && x.Status == PublicationStatus.Active, ct)) throw new DomainException("board.parent_inactive", "An active variant requires an active collection."); item.Update(request.Code, request.Name, request.Description, request.CssFilter, request.SortOrder, status); await db.SaveChangesAsync(ct); return Variant(item); }

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPost("piece-assets")]
    public async Task<PieceAssetDto> CreateAsset(SavePieceAssetRequest request, CancellationToken ct)
    { EnsureLocalAppearancePath(request.ImagePath); var parent = await db.PieceVariants.SingleOrDefaultAsync(x => x.Id == request.PieceVariantId, ct) ?? throw new KeyNotFoundException(); if (parent.Status != PublicationStatus.Active || !await db.PieceCollections.AnyAsync(x => x.Id == parent.PieceCollectionId && x.Status == PublicationStatus.Active, ct)) throw new DomainException("board.parent_inactive", "A piece resource requires an active variant and collection."); var item = PieceAsset.Create(request.PieceVariantId, request.Color, request.Piece, request.ImagePath); db.PieceAssets.Add(item); await db.SaveChangesAsync(ct); return Asset(item); }
    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPut("piece-assets/{id:guid}")]
    public async Task<PieceAssetDto> UpdateAsset(Guid id, SavePieceAssetRequest request, CancellationToken ct)
    { EnsureLocalAppearancePath(request.ImagePath); var item = await db.PieceAssets.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException(); if (item.PieceVariantId != request.PieceVariantId || item.Color != request.Color || item.Piece != request.Piece) throw new InvalidOperationException("Asset identity cannot be changed; create the target asset instead."); var previousImage = item.ImagePath; item.Update(request.ImagePath); await db.SaveChangesAsync(ct); await DeleteUnreferencedManagedMediaAsync(previousImage, ct); return Asset(item); }
    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpDelete("piece-assets/{id:guid}")]
    public async Task<IActionResult> DeleteAsset(Guid id, CancellationToken ct)
    { var item = await db.PieceAssets.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException(); var previousImage = item.ImagePath; db.PieceAssets.Remove(item); await db.SaveChangesAsync(ct); await DeleteUnreferencedManagedMediaAsync(previousImage, ct); return NoContent(); }

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPost("board-borders")]
    public async Task<BoardBorderThemeDto> CreateBorder(SaveBoardBorderThemeRequest request, CancellationToken ct)
    { EnsureLocalAppearancePath(request.ImagePath); var item = BoardBorderTheme.Create(request.Code, request.Name, request.ImagePath, request.SortOrder, Status(request.Status)); db.BoardBorderThemes.Add(item); await db.SaveChangesAsync(ct); return Border(item); }
    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPut("board-borders/{id:guid}")]
    public async Task<BoardBorderThemeDto> UpdateBorder(Guid id, SaveBoardBorderThemeRequest request, CancellationToken ct)
    { EnsureLocalAppearancePath(request.ImagePath); var item = await db.BoardBorderThemes.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new KeyNotFoundException(); var previousImage = item.ImagePath; item.Update(request.Code, request.Name, request.ImagePath, request.SortOrder, Status(request.Status)); await db.SaveChangesAsync(ct); await DeleteUnreferencedManagedMediaAsync(previousImage, ct); return Border(item); }

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpPost("media")]
    [RequestSizeLimit(MaximumImageBytes)]
    [EnableRateLimiting("media-image-upload")]
    public async Task<ManagedAppearanceImageDto> UploadMedia([FromForm] AppearanceMediaUploadRequest request, CancellationToken ct)
    {
        var image = await AcademyImageUploadPolicy.ReadAsync(request.File, MaximumImageBytes, ct)
            ?? throw new BadHttpRequestException("An image file is required.");
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var directory = Path.Combine(root, "uploads", "appearance");
        Directory.CreateDirectory(directory);
        var fileName = $"appearance-{Guid.NewGuid():N}{image.Extension}";
        var destination = Path.Combine(directory, fileName);
        var temporaryPath = destination + ".uploading";
        await System.IO.File.WriteAllBytesAsync(temporaryPath, image.Content, ct);
        System.IO.File.Move(temporaryPath, destination, true);
        return new ManagedAppearanceImageDto($"/uploads/appearance/{fileName}");
    }

    [Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration), HttpDelete("media")]
    public async Task<IActionResult> DeleteMedia([FromQuery] string path, CancellationToken ct)
    {
        if (!IsManagedAppearancePath(path)) throw new BadHttpRequestException("Only managed appearance media can be removed.");
        if (await IsReferencedAsync(path, ct)) throw new DomainException("board.media_in_use", "The image is still used by an appearance catalog record.");
        DeleteManagedMedia(path);
        return NoContent();
    }

    private static async Task<BoardAppearanceCatalogDto> BuildCatalog(ChessDbContext db, bool includeInactive, CancellationToken ct)
    {
        var themes = db.BoardThemes.AsNoTracking(); var collections = db.PieceCollections.AsNoTracking(); var variants = db.PieceVariants.AsNoTracking(); var borders = db.BoardBorderThemes.AsNoTracking();
        if (!includeInactive) { themes = themes.Where(x => x.Status == PublicationStatus.Active); collections = collections.Where(x => x.Status == PublicationStatus.Active); variants = variants.Where(x => x.Status == PublicationStatus.Active); borders = borders.Where(x => x.Status == PublicationStatus.Active); }
        var resolvedThemes = await themes.OrderBy(x => x.SortOrder).ToListAsync(ct);
        var resolvedCollections = await collections.OrderBy(x => x.SortOrder).ToListAsync(ct);
        var resolvedVariants = await variants.OrderBy(x => x.SortOrder).ToListAsync(ct);
        if (!includeInactive)
        {
            var activeCollectionIds = resolvedCollections.Select(x => x.Id).ToHashSet();
            resolvedVariants = resolvedVariants.Where(x => activeCollectionIds.Contains(x.PieceCollectionId)).ToList();
        }
        var assets = db.PieceAssets.AsNoTracking();
        // A piece image is only selectable when both its variant and its collection are active.
        // This is the same inactive-catalog rule used by public boards, now enforced server-side.
        if (!includeInactive)
        {
            var activeVariantIds = resolvedVariants.Select(x => x.Id).ToArray();
            assets = assets.Where(x => activeVariantIds.Contains(x.PieceVariantId));
        }
        return new BoardAppearanceCatalogDto(resolvedThemes.Select(Theme).ToArray(), resolvedCollections.Select(Collection).ToArray(), resolvedVariants.Select(Variant).ToArray(), (await assets.OrderBy(x => x.Piece).ToListAsync(ct)).Select(Asset).ToArray(), (await borders.OrderBy(x => x.SortOrder).ToListAsync(ct)).Select(Border).ToArray());
    }
    private static PublicationStatus Status(string value) => Enum.TryParse<PublicationStatus>(value, true, out var status) ? status : throw new ArgumentException("Estado inválido.");
    private static BoardThemeDto Theme(BoardTheme x) => new(x.Id, x.Code, x.Name, x.Description, x.BackgroundImagePath, x.LightSquareColor, x.DarkSquareColor, x.SortOrder, x.Status.ToString());
    private static PieceCollectionDto Collection(PieceCollection x) => new(x.Id, x.Code, x.Name, x.Description, x.SortOrder, x.Status.ToString());
    private static PieceVariantDto Variant(PieceVariant x) => new(x.Id, x.PieceCollectionId, x.Code, x.Name, x.Description, x.CssFilter, x.SortOrder, x.Status.ToString());
    private static PieceAssetDto Asset(PieceAsset x) => new(x.Id, x.PieceVariantId, x.Color, x.Piece, x.ImagePath);
    private static BoardBorderThemeDto Border(BoardBorderTheme x) => new(x.Id, x.Code, x.Name, x.ImagePath, x.SortOrder, x.Status.ToString());
    private async Task DeleteUnreferencedManagedMediaAsync(string? path, CancellationToken ct)
    { if (IsManagedAppearancePath(path) && !await IsReferencedAsync(path!, ct)) DeleteManagedMedia(path!); }
    private async Task<bool> IsReferencedAsync(string path, CancellationToken ct)
    {
        var references = await Task.WhenAll(
            db.BoardThemes.AnyAsync(x => x.BackgroundImagePath == path, ct),
            db.PieceAssets.AnyAsync(x => x.ImagePath == path, ct),
            db.BoardBorderThemes.AnyAsync(x => x.ImagePath == path, ct));
        return references.Any(value => value);
    }
    private static bool IsManagedAppearancePath(string? path) => path is not null && path.StartsWith("/uploads/appearance/", StringComparison.Ordinal) && path.IndexOfAny(['\\', '\r', '\n']) < 0;
    private static void EnsureLocalAppearancePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || IsManagedAppearancePath(path) || path.StartsWith("/assets/chess/", StringComparison.Ordinal)) return;
        throw new DomainException("board.invalid_media_path", "Appearance media must use a local managed path.");
    }
    private void DeleteManagedMedia(string path)
    {
        var fileName = path["/uploads/appearance/".Length..];
        if (string.IsNullOrWhiteSpace(fileName) || fileName.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar, '/', '\\']) >= 0) return;
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var candidate = Path.Combine(root, "uploads", "appearance", fileName);
        if (System.IO.File.Exists(candidate)) System.IO.File.Delete(candidate);
    }
}

public sealed class AppearanceMediaUploadRequest { public IFormFile? File { get; init; } }
