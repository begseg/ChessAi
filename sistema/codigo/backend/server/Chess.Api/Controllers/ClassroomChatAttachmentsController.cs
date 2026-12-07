using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController, Authorize, Route("api/v1/classroom-sessions/{classroomSessionId:guid}/chat-attachments")]
public sealed class ClassroomChatAttachmentsController(IRealtimeResourceAccessService access, ClassroomChatAttachmentStorage storage) : ControllerBase
{
    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpPost, EnableRateLimiting("media-image-upload")]
    public async Task<ManagedClassroomChatAttachmentDto> Upload(Guid classroomSessionId, [FromForm] ClassroomChatAttachmentUploadRequest request, CancellationToken ct)
    {
        var actor = Actor();
        var authorization = await access.AuthorizeClassroomAsync(classroomSessionId, actor, false, ct);
        if (!authorization.Allowed) throw new DomainException("classroom_attachment.not_found", "The open classroom session was not found.");
        var attachment = await storage.SaveAsync(classroomSessionId, actor, request.File, ct);
        return new ManagedClassroomChatAttachmentDto(attachment.Key, attachment.FileName, attachment.ContentType);
    }

    [HttpGet]
    public async Task<IActionResult> Download(Guid classroomSessionId, [FromQuery] string key, [FromQuery] string fileName, CancellationToken ct)
    {
        var authorization = await access.AuthorizeClassroomAsync(classroomSessionId, Actor(), false, ct);
        if (!authorization.Allowed) throw new DomainException("classroom_attachment.not_found", "The open classroom session was not found.");
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(fileName)) throw new BadHttpRequestException("The chat attachment reference is invalid.");
        if (!storage.ExistsForSession(classroomSessionId, key)) throw new DomainException("classroom_attachment.not_found", "The classroom chat attachment was not found.");
        var attachment = storage.Open(classroomSessionId, key, fileName);
        return File(attachment.Stream, attachment.ContentType, attachment.FileName, enableRangeProcessing: true);
    }
}

public sealed class ClassroomChatAttachmentUploadRequest { public IFormFile? File { get; init; } }
