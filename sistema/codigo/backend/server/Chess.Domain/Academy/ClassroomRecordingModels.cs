using Chess.Domain.Common;

namespace Chess.Domain.Academy;

public enum ClassroomRecordingStatus { Recording, Completed, Aborted }

public sealed class ClassroomRecording
{
    private ClassroomRecording() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClassroomSessionId { get; private set; }
    public Guid RecorderUserId { get; private set; }
    public ClassroomRecordingStatus Status { get; private set; }
    public string ContentType { get; private set; } = "video/webm";
    public int NextSequence { get; private set; }
    public long TotalBytes { get; private set; }
    public string? ManifestChecksum { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static ClassroomRecording Start(Guid classroomSessionId, Guid recorderUserId, DateTimeOffset startedAtUtc, DateTimeOffset expiresAtUtc)
    {
        if (classroomSessionId == Guid.Empty || recorderUserId == Guid.Empty) throw new DomainException("classroom_recording.reference_required", "Classroom and recorder are required.");
        if (expiresAtUtc <= startedAtUtc) throw new DomainException("classroom_recording.invalid_expiry", "Recording expiry must be after its start.");
        return new ClassroomRecording { ClassroomSessionId = classroomSessionId, RecorderUserId = recorderUserId, Status = ClassroomRecordingStatus.Recording, StartedAtUtc = startedAtUtc, ExpiresAtUtc = expiresAtUtc };
    }

    public void Append(int sequence, long byteCount)
    {
        if (Status != ClassroomRecordingStatus.Recording) throw new DomainException("classroom_recording.not_recording", "The recording is no longer accepting fragments.");
        if (sequence != NextSequence) throw new DomainException("classroom_recording.sequence_conflict", "The recording fragment sequence is not contiguous.");
        if (byteCount is <= 0 or > 8 * 1024 * 1024) throw new DomainException("classroom_recording.invalid_chunk_size", "Recording fragments must be between one byte and eight MiB.");
        if (TotalBytes > 512L * 1024 * 1024 - byteCount) throw new DomainException("classroom_recording.size_limit", "The recording reached its local storage limit.");
        TotalBytes += byteCount;
        NextSequence++;
    }

    public void Complete(string manifestChecksum, DateTimeOffset completedAtUtc)
    {
        if (Status != ClassroomRecordingStatus.Recording) throw new DomainException("classroom_recording.not_recording", "The recording cannot be completed.");
        if (NextSequence == 0) throw new DomainException("classroom_recording.empty", "The recording has no fragments.");
        if (string.IsNullOrWhiteSpace(manifestChecksum) || manifestChecksum.Length != 64) throw new DomainException("classroom_recording.invalid_checksum", "The recording manifest checksum is invalid.");
        Status = ClassroomRecordingStatus.Completed;
        ManifestChecksum = manifestChecksum;
        CompletedAtUtc = completedAtUtc;
    }

    public void Abort(DateTimeOffset now)
    {
        if (Status == ClassroomRecordingStatus.Completed) throw new DomainException("classroom_recording.completed_immutable", "A completed recording cannot be aborted.");
        Status = ClassroomRecordingStatus.Aborted;
        CompletedAtUtc = now;
    }
}

public sealed class ClassroomRecordingChunk
{
    private ClassroomRecordingChunk() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClassroomRecordingId { get; private set; }
    public int Sequence { get; private set; }
    public long ByteCount { get; private set; }
    public string Checksum { get; private set; } = string.Empty;
    public byte[] Payload { get; private set; } = [];
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static ClassroomRecordingChunk Create(Guid recordingId, int sequence, byte[] payload, string checksum, DateTimeOffset createdAtUtc)
    {
        if (recordingId == Guid.Empty || sequence < 0 || payload is not { Length: > 0 } || payload.Length > 8 * 1024 * 1024 || string.IsNullOrWhiteSpace(checksum) || checksum.Length != 64) throw new DomainException("classroom_recording.invalid_chunk", "The recording fragment is invalid.");
        return new ClassroomRecordingChunk { ClassroomRecordingId = recordingId, Sequence = sequence, ByteCount = payload.LongLength, Payload = payload, Checksum = checksum, CreatedAtUtc = createdAtUtc };
    }
}
