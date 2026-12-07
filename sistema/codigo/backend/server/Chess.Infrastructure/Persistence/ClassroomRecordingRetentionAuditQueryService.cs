using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class ClassroomRecordingRetentionAuditQueryService(ChessDbContext db) : IClassroomRecordingRetentionAuditQueryService
{
    public async Task<IReadOnlyCollection<ClassroomRecordingRetentionAuditDto>> ListAsync(int take, CancellationToken ct) => await db.ClassroomRecordingRetentionAudits.AsNoTracking()
        .OrderByDescending(item => item.RemovedAtUtc)
        .Take(Math.Clamp(take, 1, 200))
        .Select(item => new ClassroomRecordingRetentionAuditDto(item.Id, item.ClassroomRecordingId, item.ClassroomSessionId, item.FragmentCount, item.TotalBytes, item.ExpiredAtUtc, item.RemovedAtUtc))
        .ToListAsync(ct);
}
