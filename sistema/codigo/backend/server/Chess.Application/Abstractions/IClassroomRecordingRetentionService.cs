namespace Chess.Application.Abstractions;

public interface IClassroomRecordingRetentionService
{
    Task<int> PurgeExpiredAsync(CancellationToken ct);
}
