namespace Chess.Domain.Academy;

public sealed class ClassroomRecordingRetentionAudit
{
    private ClassroomRecordingRetentionAudit() { }
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ClassroomRecordingId { get; private set; }
    public Guid ClassroomSessionId { get; private set; }
    public int FragmentCount { get; private set; }
    public long TotalBytes { get; private set; }
    public DateTimeOffset ExpiredAtUtc { get; private set; }
    public DateTimeOffset RemovedAtUtc { get; private set; }

    public static ClassroomRecordingRetentionAudit Create(ClassroomRecording recording, DateTimeOffset removedAtUtc)
    {
        if (recording.Id == Guid.Empty || recording.ClassroomSessionId == Guid.Empty || recording.NextSequence < 0 || recording.TotalBytes < 0 || removedAtUtc < recording.ExpiresAtUtc)
            throw new Common.DomainException("classroom_recording_retention.invalid", "The recording retention audit is invalid.");
        return new ClassroomRecordingRetentionAudit
        {
            ClassroomRecordingId = recording.Id,
            ClassroomSessionId = recording.ClassroomSessionId,
            FragmentCount = recording.NextSequence,
            TotalBytes = recording.TotalBytes,
            ExpiredAtUtc = recording.ExpiresAtUtc,
            RemovedAtUtc = removedAtUtc
        };
    }
}
