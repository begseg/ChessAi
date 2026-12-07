using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;
internal sealed class ContentCatalogService(ChessDbContext db, IClock clock) : IContentCatalogService
{
    public async Task<IReadOnlyCollection<ContentCatalogItemDto>> ListAsync(string? kind, CancellationToken ct) { var query=db.CatalogEntries.AsNoTracking(); if(!string.IsNullOrWhiteSpace(kind) && Enum.TryParse<CatalogKind>(kind, true, out var parsed)) query=query.Where(x=>x.Kind==parsed); return (await query.OrderBy(x=>x.Kind).ThenBy(x=>x.SortOrder).ThenBy(x=>x.Name).ToListAsync(ct)).Select(Map).ToArray(); }
    public async Task<ContentCatalogItemDto> CreateAsync(SaveContentCatalogItemRequest request, CancellationToken ct) { var kind=Kind(request.Kind); await EnsureParentAsync(kind, request.ParentId, null, ct); var item=CatalogEntry.Create(kind, request.ParentId, request.Code, request.Name, request.Description, request.SortOrder, request.ConfigurationJson, clock.UtcNow); db.CatalogEntries.Add(item); await db.SaveChangesAsync(ct); return Map(item); }
    public async Task<ContentCatalogItemDto> UpdateAsync(Guid id, SaveContentCatalogItemRequest request, CancellationToken ct) { var item=await db.CatalogEntries.SingleOrDefaultAsync(x=>x.Id==id,ct) ?? throw new DomainException("content.not_found","Catalog item was not found."); if(item.Kind!=Kind(request.Kind)) throw new DomainException("content.kind_immutable","Catalog item kind cannot change."); await EnsureParentAsync(item.Kind, request.ParentId, item.Id, ct); item.Update(request.ParentId,request.Code,request.Name,request.Description,request.SortOrder,Status(request.Status),request.ConfigurationJson,clock.UtcNow); await db.SaveChangesAsync(ct); return Map(item); }
    private static CatalogKind Kind(string value) => Enum.TryParse<CatalogKind>(value,true,out var parsed) ? parsed : throw new DomainException("content.invalid_kind","Catalog kind is invalid.");
    private static CatalogStatus Status(string value) => Enum.TryParse<CatalogStatus>(value,true,out var parsed) ? parsed : throw new DomainException("content.invalid_status","Catalog status is invalid.");
    private async Task EnsureParentAsync(CatalogKind kind, Guid? parentId, Guid? itemId, CancellationToken ct)
    {
        CatalogKind? expected = kind switch { CatalogKind.Bot => CatalogKind.BotCategory, CatalogKind.Puzzle => CatalogKind.PuzzleTopic, CatalogKind.Lesson => CatalogKind.LessonCategory, CatalogKind.StudyChapter => CatalogKind.Study, _ => null };
        if (expected is null && parentId is not null) throw new DomainException("content.parent_not_allowed", "This catalog kind cannot have a parent.");
        if (expected is not null && parentId is null) throw new DomainException("content.parent_required", "This catalog kind requires its configured parent.");
        if (parentId == itemId) throw new DomainException("content.invalid_parent", "A catalog item cannot be its own parent.");
        if (expected is not null && !await db.CatalogEntries.AnyAsync(x => x.Id == parentId && x.Kind == expected, ct)) throw new DomainException("content.parent_not_found", "The selected parent does not match the required catalog kind.");
    }
    private static ContentCatalogItemDto Map(CatalogEntry x) => new(x.Id,x.Kind.ToString(),x.ParentId,x.Code,x.Name,x.Description,x.SortOrder,x.Status.ToString(),x.ConfigurationJson,x.UpdatedAtUtc);
}
