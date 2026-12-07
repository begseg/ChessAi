using System.Security.Cryptography;
using System.Text;
using Chess.Application.Abstractions;
using Chess.Application.Authorization;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Data;

namespace Chess.Infrastructure.Persistence;

internal sealed class ClassroomRecordingService(ChessDbContext db, IClock clock, IClassroomRealtimePublisher realtime, IAcademyScopeAccessService academyAccess, ITeachingScopeAccessService teachingAccess, IOptions<ClassroomRecordingRetentionOptions> retentionOptions) : IClassroomRecordingService
{
    private const int MaximumChunkBytes = 8 * 1024 * 1024;

    public async Task<IReadOnlyCollection<ClassroomRecordingDto>> ListAsync(Guid classroomSessionId, Guid actorUserId, CancellationToken ct)
    {
        _ = await SessionForOperatorAsync(classroomSessionId, actorUserId, ct);
        var recordings = await db.ClassroomRecordings.AsNoTracking().Where(item => item.ClassroomSessionId == classroomSessionId).OrderByDescending(item => item.StartedAtUtc).ToArrayAsync(ct);
        return recordings.Select(Map).ToArray();
    }

    public async Task<ClassroomRecordingDto> StartAsync(Guid classroomSessionId, Guid actorUserId, CancellationToken ct)
    {
        var outcome = await RetrySqlDeadlockAsync(() => StartCoreAsync(classroomSessionId, actorUserId, ct), ct);
        if (outcome.Publish) await realtime.PublishRecordingUpdatedAsync(outcome.Recording, outcome.OccurredAtUtc, ct);
        return outcome.Recording;
    }

    private async Task<RecordingStartOutcome> StartCoreAsync(Guid classroomSessionId, Guid actorUserId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await SessionForOperatorAsync(classroomSessionId, actorUserId, ct);
        if (session.Status != ClassroomStatus.Open) throw new DomainException("classroom_recording.classroom_not_open", "The classroom must be open before recording.");
        var active = await db.ClassroomRecordings.SingleOrDefaultAsync(item => item.ClassroomSessionId == classroomSessionId && item.Status == ClassroomRecordingStatus.Recording, ct);
        if (active is not null)
        {
            if (active.RecorderUserId == actorUserId)
            {
                if (transaction is not null) await transaction.CommitAsync(ct);
                return new RecordingStartOutcome(Map(active), false, clock.UtcNow);
            }
            throw new DomainException("classroom_recording.already_active", "Another operator is recording this classroom.");
        }
        var now = clock.UtcNow;
        var recording = ClassroomRecording.Start(classroomSessionId, actorUserId, now, now.AddDays(retentionOptions.Value.RetentionDays));
        db.ClassroomRecordings.Add(recording);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException exception) when (IsActiveRecordingConflict(exception))
        {
            db.ChangeTracker.Clear();
            if (transaction is not null) await transaction.RollbackAsync(ct);
            var durable = await db.ClassroomRecordings.AsNoTracking().SingleOrDefaultAsync(item => item.ClassroomSessionId == classroomSessionId && item.Status == ClassroomRecordingStatus.Recording, ct);
            if (durable is not null && durable.RecorderUserId == actorUserId) return new RecordingStartOutcome(Map(durable), false, clock.UtcNow);
            throw new DomainException("classroom_recording.already_active", "Another operator is recording this classroom.");
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new RecordingStartOutcome(Map(recording), true, now);
    }

    public async Task<ClassroomRecordingDto> AppendChunkAsync(Guid classroomSessionId, Guid recordingId, int sequence, Stream content, string? contentType, Guid actorUserId, CancellationToken ct)
    {
        _ = await SessionForOperatorAsync(classroomSessionId, actorUserId, ct);
        if (!string.Equals(contentType?.Split(';')[0].Trim(), "video/webm", StringComparison.OrdinalIgnoreCase)) throw new DomainException("classroom_recording.invalid_content_type", "Recording fragments must be video/webm.");
        var payload = await ReadChunkAsync(content, ct);
        var checksum = Convert.ToHexString(SHA256.HashData(payload));
        var recording = await db.ClassroomRecordings.SingleOrDefaultAsync(item => item.Id == recordingId && item.ClassroomSessionId == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.not_found", "Recording was not found.");
        if (recording.RecorderUserId != actorUserId) throw new DomainException("classroom_recording.not_found", "Recording was not found.");
        var existing = await db.ClassroomRecordingChunks.AsNoTracking().SingleOrDefaultAsync(item => item.ClassroomRecordingId == recordingId && item.Sequence == sequence, ct);
        if (existing is not null)
        {
            if (!string.Equals(existing.Checksum, checksum, StringComparison.Ordinal)) throw new DomainException("classroom_recording.chunk_replay_conflict", "The repeated fragment has different content.");
            return Map(recording);
        }
        recording.Append(sequence, payload.LongLength);
        db.ClassroomRecordingChunks.Add(ClassroomRecordingChunk.Create(recordingId, sequence, payload, checksum, clock.UtcNow));
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException exception) when (IsRecordingChunkReplayConflict(exception))
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomRecordings.AsNoTracking().SingleOrDefaultAsync(item => item.Id == recordingId && item.ClassroomSessionId == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.not_found", "Recording was not found.");
            var durableChunk = await db.ClassroomRecordingChunks.AsNoTracking().SingleOrDefaultAsync(item => item.ClassroomRecordingId == recordingId && item.Sequence == sequence, ct);
            if (durableChunk is not null && string.Equals(durableChunk.Checksum, checksum, StringComparison.Ordinal)) return Map(durable);
            throw new DomainException("classroom_recording.sequence_conflict", "The recording fragment sequence changed while it was being saved.");
        }
        return Map(recording);
    }

    public async Task<ClassroomRecordingDto> CompleteAsync(Guid classroomSessionId, Guid recordingId, Guid actorUserId, CancellationToken ct)
    {
        _ = await SessionForOperatorAsync(classroomSessionId, actorUserId, ct);
        var recording = await db.ClassroomRecordings.SingleOrDefaultAsync(item => item.Id == recordingId && item.ClassroomSessionId == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.not_found", "Recording was not found.");
        if (recording.RecorderUserId != actorUserId) throw new DomainException("classroom_recording.not_found", "Recording was not found.");
        if (recording.Status == ClassroomRecordingStatus.Completed) return Map(recording);
        var chunks = await db.ClassroomRecordingChunks.AsNoTracking().Where(item => item.ClassroomRecordingId == recordingId).OrderBy(item => item.Sequence).ToArrayAsync(ct);
        EnsureManifestIsConsistent(recording, chunks);
        recording.Complete(ManifestChecksum(chunks), clock.UtcNow);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomRecordings.AsNoTracking().SingleOrDefaultAsync(item => item.Id == recordingId && item.ClassroomSessionId == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.not_found", "Recording was not found.");
            if (durable.Status == ClassroomRecordingStatus.Completed) return Map(durable);
            throw new DomainException("classroom_recording.sequence_conflict", "The recording changed while it was being completed.");
        }
        var result = Map(recording);
        await realtime.PublishRecordingUpdatedAsync(result, clock.UtcNow, ct);
        return result;
    }

    public async Task<ClassroomRecordingDto> AbortAsync(Guid classroomSessionId, Guid recordingId, Guid actorUserId, CancellationToken ct)
    {
        _ = await SessionForOperatorAsync(classroomSessionId, actorUserId, ct);
        var recording = await db.ClassroomRecordings.SingleOrDefaultAsync(item => item.Id == recordingId && item.ClassroomSessionId == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.not_found", "Recording was not found.");
        if (recording.RecorderUserId != actorUserId) throw new DomainException("classroom_recording.not_found", "Recording was not found.");
        if (recording.Status == ClassroomRecordingStatus.Aborted) return Map(recording);
        recording.Abort(clock.UtcNow);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomRecordings.AsNoTracking().SingleOrDefaultAsync(item => item.Id == recordingId && item.ClassroomSessionId == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.not_found", "Recording was not found.");
            if (durable.Status == ClassroomRecordingStatus.Aborted) return Map(durable);
            throw new DomainException("classroom_recording.sequence_conflict", "The recording changed while it was being aborted.");
        }
        var result = Map(recording);
        await realtime.PublishRecordingUpdatedAsync(result, clock.UtcNow, ct);
        return result;
    }

    public async Task<ClassroomRecordingDownload> OpenDownloadAsync(Guid classroomSessionId, Guid recordingId, Guid actorUserId, CancellationToken ct)
    {
        _ = await SessionForOperatorAsync(classroomSessionId, actorUserId, ct);
        var recording = await db.ClassroomRecordings.AsNoTracking().SingleOrDefaultAsync(item => item.Id == recordingId && item.ClassroomSessionId == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.not_found", "Recording was not found.");
        if (recording.Status != ClassroomRecordingStatus.Completed) throw new DomainException("classroom_recording.not_completed", "Only completed recordings can be downloaded.");
        if (recording.ExpiresAtUtc <= clock.UtcNow) throw new DomainException("classroom_recording.expired", "This recording is no longer retained locally.");
        var chunks = await db.ClassroomRecordingChunks.AsNoTracking().Where(item => item.ClassroomRecordingId == recordingId).OrderBy(item => item.Sequence).ToArrayAsync(ct);
        EnsureManifestIsConsistent(recording, chunks);
        if (!string.Equals(recording.ManifestChecksum, ManifestChecksum(chunks), StringComparison.Ordinal))
            throw new DomainException("classroom_recording.manifest_inconsistent", "The recording fragments do not match the durable recording manifest.");
        return new ClassroomRecordingDownload($"aula-{classroomSessionId:N}-{recording.StartedAtUtc:yyyyMMddHHmm}.webm", chunks.Select(item => item.Payload).ToArray());
    }

    private async Task<ClassroomSession> SessionForOperatorAsync(Guid classroomSessionId, Guid actorUserId, CancellationToken ct)
    {
        var session = await db.ClassroomSessions.SingleOrDefaultAsync(item => item.Id == classroomSessionId, ct) ?? throw new DomainException("classroom_recording.classroom_not_found", "Classroom session was not found.");
        var isAssignedTeacher = await teachingAccess.CanTeachSessionAsync(classroomSessionId, actorUserId, ct);
        if (isAssignedTeacher) return session;
        var allowed = await academyAccess.CanPerformAcademyActionAsync(session.AcademyId, actorUserId, BackofficeResource.ClassroomRecording, BackofficeAction.Operate, ct);
        if (!allowed) throw new DomainException("classroom_recording.classroom_not_found", "Classroom session was not found.");
        return session;
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await operation();
            }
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

    private static bool IsActiveRecordingConflict(DbUpdateException exception) =>
        exception.ToString().Contains("IX_ClassroomRecordings_ClassroomSessionId_Status", StringComparison.OrdinalIgnoreCase);

    private static bool IsRecordingChunkReplayConflict(DbUpdateException exception) =>
        exception.ToString().Contains("IX_ClassroomRecordingChunks_ClassroomRecordingId_Sequence", StringComparison.OrdinalIgnoreCase);

    private sealed record RecordingStartOutcome(ClassroomRecordingDto Recording, bool Publish, DateTimeOffset OccurredAtUtc);

    private static async Task<byte[]> ReadChunkAsync(Stream content, CancellationToken ct)
    {
        await using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaximumChunkBytes) throw new DomainException("classroom_recording.invalid_chunk_size", "Recording fragments must be at most eight MiB.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), ct);
        }
        if (buffer.Length == 0) throw new DomainException("classroom_recording.invalid_chunk_size", "Recording fragments cannot be empty.");
        return buffer.ToArray();
    }

    private static string ManifestChecksum(IEnumerable<ClassroomRecordingChunk> chunks)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var chunk in chunks) hash.AppendData(Encoding.UTF8.GetBytes($"{chunk.Sequence}:{chunk.ByteCount}:{chunk.Checksum}\n"));
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    private static void EnsureManifestIsConsistent(ClassroomRecording recording, ClassroomRecordingChunk[] chunks)
    {
        var sequenceIsContiguous = chunks.Length == recording.NextSequence
            && chunks.Select((chunk, index) => chunk.Sequence == index).All(value => value);
        var totalMatches = chunks.Sum(chunk => chunk.ByteCount) == recording.TotalBytes;
        if (!sequenceIsContiguous || !totalMatches)
            throw new DomainException("classroom_recording.manifest_inconsistent", "The recording fragments do not match the durable recording manifest.");
    }

    private static ClassroomRecordingDto Map(ClassroomRecording item) => new(item.Id, item.ClassroomSessionId, item.RecorderUserId, item.Status.ToString(), item.ContentType, item.NextSequence, item.TotalBytes, item.ManifestChecksum, item.StartedAtUtc, item.CompletedAtUtc, item.ExpiresAtUtc);
}
