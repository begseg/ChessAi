using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IClassroomRecordingRetentionAuditQueryService
{
    Task<IReadOnlyCollection<ClassroomRecordingRetentionAuditDto>> ListAsync(int take, CancellationToken ct);
}
