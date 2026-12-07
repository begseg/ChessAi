using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IClassroomRecordingService
{
    Task<IReadOnlyCollection<ClassroomRecordingDto>> ListAsync(Guid classroomSessionId, Guid actorUserId, CancellationToken ct);
    Task<ClassroomRecordingDto> StartAsync(Guid classroomSessionId, Guid actorUserId, CancellationToken ct);
    Task<ClassroomRecordingDto> AppendChunkAsync(Guid classroomSessionId, Guid recordingId, int sequence, Stream content, string? contentType, Guid actorUserId, CancellationToken ct);
    Task<ClassroomRecordingDto> CompleteAsync(Guid classroomSessionId, Guid recordingId, Guid actorUserId, CancellationToken ct);
    Task<ClassroomRecordingDto> AbortAsync(Guid classroomSessionId, Guid recordingId, Guid actorUserId, CancellationToken ct);
    Task<ClassroomRecordingDownload> OpenDownloadAsync(Guid classroomSessionId, Guid recordingId, Guid actorUserId, CancellationToken ct);
}

public sealed record ClassroomRecordingDownload(string FileName, IReadOnlyCollection<byte[]> Fragments);
