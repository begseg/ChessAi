using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class MessagingCatalogService(ChessDbContext db, IClock clock) : IMessagingCatalogService
{
    public async Task<IReadOnlyCollection<AnnouncementDto>> ListAnnouncementsAsync(bool onlyPublished, CancellationToken ct)
    {
        var now = clock.UtcNow; var query = db.Announcements.AsNoTracking();
        if (onlyPublished) query = query.Where(x => x.Status == PublicationStatus.Active && x.StartsAtUtc <= now && x.EndsAtUtc >= now);
        return (await query.OrderByDescending(x => x.StartsAtUtc).ToListAsync(ct)).Select(Map).ToArray();
    }
    public async Task<AnnouncementDto> GetAnnouncementAsync(Guid id, CancellationToken ct) => Map(await db.Announcements.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("announcement.not_found", "Announcement was not found."));
    public async Task<AnnouncementDto> CreateAnnouncementAsync(SaveAnnouncementRequest request, CancellationToken ct) { var item = Announcement.Create(request.Title, request.ShortDescription, request.Description, request.StartsAtUtc, request.EndsAtUtc, Status(request.Status), clock.UtcNow); db.Announcements.Add(item); await db.SaveChangesAsync(ct); return Map(item); }
    public async Task<AnnouncementDto> UpdateAnnouncementAsync(Guid id, SaveAnnouncementRequest request, CancellationToken ct) { var item = await db.Announcements.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("announcement.not_found", "Announcement was not found."); item.Update(request.Title, request.ShortDescription, request.Description, request.StartsAtUtc, request.EndsAtUtc, Status(request.Status), clock.UtcNow); await db.SaveChangesAsync(ct); return Map(item); }
    public async Task<AnnouncementDto> UpdateAnnouncementImageAsync(Guid id, string? imagePath, CancellationToken ct) { var item = await db.Announcements.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("announcement.not_found", "Announcement was not found."); EnsureImagePath("announcements", id, imagePath); item.SetImage(imagePath); await db.SaveChangesAsync(ct); return Map(item); }
    public async Task<IReadOnlyCollection<BroadcastDto>> ListBroadcastsAsync(bool onlyPublished, CancellationToken ct)
    {
        var now = clock.UtcNow; var query = db.Broadcasts.AsNoTracking();
        if (onlyPublished) query = query.Where(x => x.Status == PublicationStatus.Active && x.StartsAtUtc <= now && (!x.EndsAtUtc.HasValue || x.EndsAtUtc >= now));
        return (await query.OrderByDescending(x => x.StartsAtUtc).ToListAsync(ct)).Select(Map).ToArray();
    }
    public async Task<BroadcastDto> GetBroadcastAsync(Guid id, CancellationToken ct) => Map(await db.Broadcasts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("broadcast.not_found", "Broadcast was not found."));
    public async Task<BroadcastDto> CreateBroadcastAsync(SaveBroadcastRequest request, CancellationToken ct) { var item = Broadcast.Create(request.Title, request.Description ?? string.Empty, request.LinkUrl, request.StartsAtUtc, request.EndsAtUtc, Status(request.Status), clock.UtcNow); db.Broadcasts.Add(item); await db.SaveChangesAsync(ct); return Map(item); }
    public async Task<BroadcastDto> UpdateBroadcastAsync(Guid id, SaveBroadcastRequest request, CancellationToken ct) { var item = await db.Broadcasts.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("broadcast.not_found", "Broadcast was not found."); item.Update(request.Title, request.Description ?? string.Empty, request.LinkUrl, request.StartsAtUtc, request.EndsAtUtc, Status(request.Status), clock.UtcNow); await db.SaveChangesAsync(ct); return Map(item); }
    public async Task<BroadcastDto> UpdateBroadcastImageAsync(Guid id, string? imagePath, CancellationToken ct) { var item = await db.Broadcasts.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("broadcast.not_found", "Broadcast was not found."); EnsureImagePath("broadcasts", id, imagePath); item.SetImage(imagePath); await db.SaveChangesAsync(ct); return Map(item); }
    private static PublicationStatus Status(string value) => Enum.TryParse<PublicationStatus>(value, true, out var status) ? status : throw new DomainException("message.invalid_status", "Message status is invalid.");
    private static void EnsureImagePath(string kind, Guid id, string? path) { if (string.IsNullOrWhiteSpace(path)) return; var prefix = $"/uploads/messages/{kind}/{id:D}/image."; if (!path.StartsWith(prefix, StringComparison.Ordinal) || path[prefix.Length..] is not ("png" or "jpg" or "jpeg" or "webp")) throw new DomainException("message.invalid_image_path", "Message image must use local managed storage."); }
    private static AnnouncementDto Map(Announcement x) => new(x.Id, x.Title, x.ShortDescription, x.Description, x.PublicImagePath, x.StartsAtUtc, x.EndsAtUtc, x.Status.ToString());
    private static BroadcastDto Map(Broadcast x) => new(x.Id, x.Title, x.Description, x.LinkUrl, x.PublicImagePath, x.StartsAtUtc, x.EndsAtUtc, x.Status.ToString());
}
