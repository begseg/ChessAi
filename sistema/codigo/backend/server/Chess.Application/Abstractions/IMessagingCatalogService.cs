using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IMessagingCatalogService
{
    Task<IReadOnlyCollection<AnnouncementDto>> ListAnnouncementsAsync(bool onlyPublished, CancellationToken ct);
    Task<AnnouncementDto> GetAnnouncementAsync(Guid id, CancellationToken ct);
    Task<AnnouncementDto> CreateAnnouncementAsync(SaveAnnouncementRequest request, CancellationToken ct);
    Task<AnnouncementDto> UpdateAnnouncementAsync(Guid id, SaveAnnouncementRequest request, CancellationToken ct);
    Task<AnnouncementDto> UpdateAnnouncementImageAsync(Guid id, string? imagePath, CancellationToken ct);
    Task<IReadOnlyCollection<BroadcastDto>> ListBroadcastsAsync(bool onlyPublished, CancellationToken ct);
    Task<BroadcastDto> GetBroadcastAsync(Guid id, CancellationToken ct);
    Task<BroadcastDto> CreateBroadcastAsync(SaveBroadcastRequest request, CancellationToken ct);
    Task<BroadcastDto> UpdateBroadcastAsync(Guid id, SaveBroadcastRequest request, CancellationToken ct);
    Task<BroadcastDto> UpdateBroadcastImageAsync(Guid id, string? imagePath, CancellationToken ct);
}
