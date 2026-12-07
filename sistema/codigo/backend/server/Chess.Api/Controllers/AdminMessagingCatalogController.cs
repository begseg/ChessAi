using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController]
[Route("api/v1/admin/messages")]
[Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration)]
public sealed class AdminMessagingCatalogController(IMessagingCatalogService service, IWebHostEnvironment environment) : ControllerBase
{
    private const long MaximumImageBytes = 5 * 1024 * 1024;
    [HttpGet("announcements")] public Task<IReadOnlyCollection<AnnouncementDto>> Announcements(CancellationToken ct) => service.ListAnnouncementsAsync(false, ct);
    [HttpGet("announcements/{id:guid}")] public Task<AnnouncementDto> Announcement(Guid id, CancellationToken ct) => service.GetAnnouncementAsync(id, ct);
    [HttpPost("announcements")] public Task<AnnouncementDto> CreateAnnouncement(SaveAnnouncementRequest request, CancellationToken ct) => service.CreateAnnouncementAsync(request, ct);
    [HttpPut("announcements/{id:guid}")] public Task<AnnouncementDto> UpdateAnnouncement(Guid id, SaveAnnouncementRequest request, CancellationToken ct) => service.UpdateAnnouncementAsync(id, request, ct);
    [HttpGet("broadcasts")] public Task<IReadOnlyCollection<BroadcastDto>> Broadcasts(CancellationToken ct) => service.ListBroadcastsAsync(false, ct);
    [HttpGet("broadcasts/{id:guid}")] public Task<BroadcastDto> Broadcast(Guid id, CancellationToken ct) => service.GetBroadcastAsync(id, ct);
    [HttpPost("broadcasts")] public Task<BroadcastDto> CreateBroadcast(SaveBroadcastRequest request, CancellationToken ct) => service.CreateBroadcastAsync(request, ct);
    [HttpPut("broadcasts/{id:guid}")] public Task<BroadcastDto> UpdateBroadcast(Guid id, SaveBroadcastRequest request, CancellationToken ct) => service.UpdateBroadcastAsync(id, request, ct);

    [HttpPost("{kind:regex(^announcements$|^broadcasts$)}/{id:guid}/image")]
    [RequestSizeLimit(MaximumImageBytes), EnableRateLimiting("media-image-upload")]
    public async Task<IActionResult> UploadImage(string kind, Guid id, [FromForm] MessageImageUploadRequest request, CancellationToken ct)
    {
        // Resolve before writing so a guessed identifier cannot create orphan media directories.
        if (kind == "announcements") await service.GetAnnouncementAsync(id, ct); else await service.GetBroadcastAsync(id, ct);
        var image = await AcademyImageUploadPolicy.ReadAsync(request.File, MaximumImageBytes, ct) ?? throw new BadHttpRequestException("An image file is required.");
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var directory = Path.Combine(root, "uploads", "messages", kind, id.ToString("D")); Directory.CreateDirectory(directory);
        var destination = Path.Combine(directory, $"image{image.Extension}"); var temporary = destination + ".uploading";
        await System.IO.File.WriteAllBytesAsync(temporary, image.Content, ct); System.IO.File.Move(temporary, destination, true);
        var path = $"/uploads/messages/{kind}/{id:D}/image{image.Extension}";
        return Ok(kind == "announcements" ? await service.UpdateAnnouncementImageAsync(id, path, ct) : await service.UpdateBroadcastImageAsync(id, path, ct));
    }
    [HttpDelete("{kind:regex(^announcements$|^broadcasts$)}/{id:guid}/image")]
    public async Task<IActionResult> RemoveImage(string kind, Guid id, CancellationToken ct) => Ok(kind == "announcements" ? await service.UpdateAnnouncementImageAsync(id, null, ct) : await service.UpdateBroadcastImageAsync(id, null, ct));
}

[ApiController]
[Route("api/v1/messages/catalog")]
public sealed class PublicMessagingCatalogController(IMessagingCatalogService service) : ControllerBase
{
    [AllowAnonymous, HttpGet("announcements")] public Task<IReadOnlyCollection<AnnouncementDto>> Announcements(CancellationToken ct) => service.ListAnnouncementsAsync(true, ct);
    [AllowAnonymous, HttpGet("broadcasts")] public Task<IReadOnlyCollection<BroadcastDto>> Broadcasts(CancellationToken ct) => service.ListBroadcastsAsync(true, ct);
}

public sealed class MessageImageUploadRequest { public IFormFile? File { get; init; } }
