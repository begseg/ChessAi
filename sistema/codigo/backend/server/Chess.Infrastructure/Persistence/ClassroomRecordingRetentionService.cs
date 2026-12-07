using Chess.Application.Abstractions;
using Chess.Domain.Academy;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class ClassroomRecordingRetentionService(ChessDbContext db, IClock clock) : IClassroomRecordingRetentionService
{
    public Task<int> PurgeExpiredAsync(CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => PurgeExpiredCoreAsync(ct), ct);

    private async Task<int> PurgeExpiredCoreAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        var expired = await db.ClassroomRecordings.Where(item => item.ExpiresAtUtc <= now).ToArrayAsync(ct);
        if (expired.Length == 0)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return 0;
        }
        var expiredIds = expired.Select(item => item.Id).ToArray();
        db.ClassroomRecordingRetentionAudits.AddRange(expired.Select(item => ClassroomRecordingRetentionAudit.Create(item, now)));
        db.ClassroomRecordingChunks.RemoveRange(await db.ClassroomRecordingChunks.Where(item => expiredIds.Contains(item.ClassroomRecordingId)).ToArrayAsync(ct));
        db.ClassroomRecordings.RemoveRange(expired);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return expiredIds.Length;
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await operation(); }
            catch (Exception exception) when (db.Database.IsSqlServer() && attempt < maximumAttempts && IsSqlDeadlock(exception))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }
    }

    private static bool IsSqlDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            if (current is SqlException { Number: 1205 }) return true;
        return false;
    }
}
