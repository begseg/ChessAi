using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/classrooms/{classroomSessionId:guid}/recordings")]
public sealed class ClassroomRecordingsController(IClassroomRecordingService service) : ControllerBase
{
    private const long MaximumFragmentBytes = 8 * 1024 * 1024;

    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpGet]
    public Task<IReadOnlyCollection<ClassroomRecordingDto>> List(Guid classroomSessionId, CancellationToken ct) => service.ListAsync(classroomSessionId, Actor(), ct);

    [HttpPost]
    public Task<ClassroomRecordingDto> Start(Guid classroomSessionId, CancellationToken ct) => service.StartAsync(classroomSessionId, Actor(), ct);

    [HttpPut("{recordingId:guid}/fragments/{sequence:int}")]
    [Consumes("video/webm")]
    [RequestSizeLimit(MaximumFragmentBytes)]
    [EnableRateLimiting("recording-fragment-upload")]
    public Task<ClassroomRecordingDto> Append(Guid classroomSessionId, Guid recordingId, int sequence, CancellationToken ct) => service.AppendChunkAsync(classroomSessionId, recordingId, sequence, Request.Body, Request.ContentType, Actor(), ct);

    [HttpPost("{recordingId:guid}/complete")]
    public Task<ClassroomRecordingDto> Complete(Guid classroomSessionId, Guid recordingId, CancellationToken ct) => service.CompleteAsync(classroomSessionId, recordingId, Actor(), ct);

    [HttpPost("{recordingId:guid}/abort")]
    public Task<ClassroomRecordingDto> Abort(Guid classroomSessionId, Guid recordingId, CancellationToken ct) => service.AbortAsync(classroomSessionId, recordingId, Actor(), ct);

    [HttpGet("{recordingId:guid}/download")]
    public async Task<FileStreamResult> Download(Guid classroomSessionId, Guid recordingId, CancellationToken ct)
    {
        var recording = await service.OpenDownloadAsync(classroomSessionId, recordingId, Actor(), ct);
        return File(new ConcatenatedReadStream(recording.Fragments), "video/webm", recording.FileName, enableRangeProcessing: false);
    }
}
