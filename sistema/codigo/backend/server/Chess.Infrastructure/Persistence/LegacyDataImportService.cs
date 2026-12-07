using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Domain.Legacy;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Chess.Infrastructure.Persistence;

/// <summary>Explicit, local-only import of the approved legacy <c>Pais</c> contract.</summary>
internal sealed class LegacyDataImportService(ChessDbContext db, IClock clock) : ILegacyDataImportService
{
    public Task<LegacyCountryImportBatchDto> ImportCountriesAsync(ImportLegacyCountriesRequest request, Guid actor, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => ImportCountriesCoreAsync(request, actor, ct), ct);

    public async Task<LegacyImportPreviewDto> PreviewCountriesAsync(ImportLegacyCountriesRequest request, Guid actor, CancellationToken ct) =>
        ToPreview("countries", await RetrySqlDeadlockAsync(() => ImportCountriesCoreAsync(request, actor, ct, preview: true), ct));

    private async Task<LegacyCountryImportBatchDto> ImportCountriesCoreAsync(ImportLegacyCountriesRequest request, Guid actor, CancellationToken ct, bool preview = false)
    {
        var rows = request.Rows?.ToArray() ?? [];
        if (rows.Length is < 1 or > 10_000)
            throw new DomainException("legacy_import.invalid_rows", "An import batch must contain between one and ten thousand rows.");

        var sourceLabel = (request.SourceLabel ?? string.Empty).Trim();
        var contentSha256 = BatchFingerprint(sourceLabel, rows);

        await using IDbContextTransaction? transaction = db.Database.IsSqlServer()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        var existing = await db.LegacyCountryImportBatches.SingleOrDefaultAsync(item => item.MappingReviewId == request.MappingReviewId && item.ContentSha256 == contentSha256, ct);
        if (existing is not null)
        {
            var existingRows = await db.LegacyCountryImportRows.Where(item => item.BatchId == existing.Id).OrderBy(item => item.RowOrder).ToListAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return Map(existing, existingRows);
        }

        var review = await db.LegacyXmlTableMappingReviews.SingleOrDefaultAsync(item => item.Id == request.MappingReviewId, ct)
            ?? throw new DomainException("legacy_import.mapping_review_not_found", "The approved country mapping review was not found.");
        var staging = await db.LegacyXmlStagingRecords.SingleOrDefaultAsync(item => item.Id == review.StagingId, ct)
            ?? throw new DomainException("legacy_import.staging_not_found", "The reviewed staging record was not found.");
        ValidateCountryReview(review, staging);

        var batch = LegacyCountryImportBatch.Create(review.Id, review.ContentSha256, actor, sourceLabel, contentSha256, rows.Length, clock.UtcNow);
        var requestedCodes = rows.Select(row => NormalizeCode(row.Code)).Where(code => code is not null).Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var existingCountries = (await db.ReferenceCountries.Where(country => requestedCodes.Contains(country.Code)).ToListAsync(ct))
            .ToDictionary(country => country.Code, StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sourceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var auditRows = new List<LegacyCountryImportRow>(rows.Length);
        var imported = 0;
        var skipped = 0;
        var quarantined = 0;

        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            var code = NormalizeCode(row.Code);
            var sourceKey = SourceKey(code, index, sourceKeys);
            var rowSha = RowFingerprint(row);
            if (code is null)
            {
                auditRows.Add(LegacyCountryImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "country.code_required", clock.UtcNow));
                quarantined++;
                continue;
            }
            if (!IsSafeCode(code))
            {
                auditRows.Add(LegacyCountryImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "country.code_invalid", clock.UtcNow));
                quarantined++;
                continue;
            }
            if (!seen.Add(code))
            {
                auditRows.Add(LegacyCountryImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "country.duplicate_source_code", clock.UtcNow));
                quarantined++;
                continue;
            }
            if (!string.IsNullOrWhiteSpace(row.FlagImagePath))
            {
                auditRows.Add(LegacyCountryImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "country.flag_requires_managed_media_migration", clock.UtcNow));
                quarantined++;
                continue;
            }
            if (existingCountries.TryGetValue(code, out var existingCountry))
            {
                auditRows.Add(LegacyCountryImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Skipped, existingCountry.Id, "country.already_exists", clock.UtcNow));
                skipped++;
                continue;
            }

            try
            {
                var country = ReferenceCountry.Create(code, row.Name ?? string.Empty, null);
                db.ReferenceCountries.Add(country);
                existingCountries.Add(code, country);
                auditRows.Add(LegacyCountryImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Imported, country.Id, string.Empty, clock.UtcNow));
                imported++;
            }
            catch (DomainException exception)
            {
                auditRows.Add(LegacyCountryImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, exception.Code, clock.UtcNow));
                quarantined++;
            }
        }

        batch.Complete(imported, skipped, quarantined, clock.UtcNow);
        db.LegacyCountryImportBatches.Add(batch);
        db.LegacyCountryImportRows.AddRange(auditRows);
        if (preview)
        {
            var planned = Map(batch, auditRows);
            db.ChangeTracker.Clear();
            return planned;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(batch, auditRows);
    }

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await action(); }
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
        {
            if (current is SqlException { Number: 1205 }) return true;
        }
        return false;
    }

    public async Task<IReadOnlyCollection<LegacyCountryImportBatchDto>> ListCountryBatchesAsync(CancellationToken ct)
    {
        var batches = await db.LegacyCountryImportBatches.AsNoTracking().OrderByDescending(item => item.BatchOrder).Take(100).ToListAsync(ct);
        var batchIds = batches.Select(item => item.Id).ToArray();
        var rows = await db.LegacyCountryImportRows.AsNoTracking().Where(item => batchIds.Contains(item.BatchId)).OrderBy(item => item.RowOrder).ToListAsync(ct);
        return batches.Select(batch => Map(batch, rows.Where(row => row.BatchId == batch.Id))).ToArray();
    }

    public async Task<LegacyImportActivationPreviewDto> PreviewCountryBatchActivationAsync(Guid batchId, string action, CancellationToken ct)
    {
        var revert = ParseActivationAction(action);
        var batch = await db.LegacyCountryImportBatches.AsNoTracking().SingleOrDefaultAsync(item => item.Id == batchId, ct)
            ?? throw new DomainException("legacy_import.batch_not_found", "The country import batch was not found.");
        var countryIds = await db.LegacyCountryImportRows.AsNoTracking()
            .Where(item => item.BatchId == batchId && item.Disposition == LegacyImportRowDisposition.Imported && item.TargetCountryId.HasValue)
            .Select(item => item.TargetCountryId!.Value).Distinct().ToArrayAsync(ct);
        var existing = countryIds.Length == 0 ? 0 : await db.ReferenceCountries.CountAsync(item => countryIds.Contains(item.Id), ct);
        var academyDependencies = revert && countryIds.Length > 0
            ? await db.Academies.CountAsync(item => item.CountryId.HasValue && countryIds.Contains(item.CountryId.Value), ct)
            : 0;
        var blockers = new List<string>();
        if (existing != countryIds.Length) blockers.Add($"country.destination_missing:{countryIds.Length - existing}");
        if (academyDependencies > 0) blockers.Add($"country.academy_dependencies:{academyDependencies}");
        return ActivationPreview("countries", batchId, revert, batch.IsReverted, countryIds.Length, blockers);
    }

    public Task<LegacyCountryImportBatchDto> RevertCountryBatchAsync(Guid batchId, Guid actor, CancellationToken ct) =>
        ChangeCountryBatchActivationAsync(batchId, actor, revert: true, ct);

    public Task<LegacyCountryImportBatchDto> RestoreCountryBatchAsync(Guid batchId, Guid actor, CancellationToken ct) =>
        ChangeCountryBatchActivationAsync(batchId, actor, revert: false, ct);

    public Task<LegacyAcademyImportBatchDto> ImportAcademiesAsync(ImportLegacyAcademiesRequest request, Guid actor, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => ImportAcademiesCoreAsync(request, actor, ct), ct);

    public async Task<LegacyImportPreviewDto> PreviewAcademiesAsync(ImportLegacyAcademiesRequest request, Guid actor, CancellationToken ct) =>
        ToPreview("academies", await RetrySqlDeadlockAsync(() => ImportAcademiesCoreAsync(request, actor, ct, preview: true), ct));

    private async Task<LegacyAcademyImportBatchDto> ImportAcademiesCoreAsync(ImportLegacyAcademiesRequest request, Guid actor, CancellationToken ct, bool preview = false)
    {
        var rows = request.Rows?.ToArray() ?? [];
        if (rows.Length is < 1 or > 10_000)
            throw new DomainException("legacy_import.invalid_rows", "An import batch must contain between one and ten thousand rows.");

        var sourceLabel = (request.SourceLabel ?? string.Empty).Trim();
        var contentSha256 = AcademyBatchFingerprint(sourceLabel, rows);
        await using IDbContextTransaction? transaction = db.Database.IsSqlServer()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        var existing = await db.LegacyAcademyImportBatches.SingleOrDefaultAsync(item => item.MappingReviewId == request.MappingReviewId && item.ContentSha256 == contentSha256, ct);
        if (existing is not null)
        {
            var existingRows = await db.LegacyAcademyImportRows.Where(item => item.BatchId == existing.Id).OrderBy(item => item.RowOrder).ToListAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return Map(existing, existingRows);
        }

        var review = await db.LegacyXmlTableMappingReviews.SingleOrDefaultAsync(item => item.Id == request.MappingReviewId, ct)
            ?? throw new DomainException("legacy_import.mapping_review_not_found", "The approved academy mapping review was not found.");
        var staging = await db.LegacyXmlStagingRecords.SingleOrDefaultAsync(item => item.Id == review.StagingId, ct)
            ?? throw new DomainException("legacy_import.staging_not_found", "The reviewed staging record was not found.");
        ValidateAcademyReview(review, staging);

        var batch = LegacyAcademyImportBatch.Create(review.Id, review.ContentSha256, actor, sourceLabel, contentSha256, rows.Length, clock.UtcNow);
        var requestedCodes = rows.Select(row => NormalizeCode(row.Code)).Where(code => code is not null).Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var existingAcademies = (await db.Academies.Where(item => requestedCodes.Contains(item.Code)).ToListAsync(ct))
            .ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);
        var ownerIds = rows.Where(row => row.OwnerUserId != Guid.Empty).Select(row => row.OwnerUserId).Distinct().ToArray();
        var activeOwners = (await db.Users.Where(item => ownerIds.Contains(item.Id) && item.IsActive).ToListAsync(ct))
            .Select(item => item.Id).ToHashSet();
        var countryIds = rows.Where(row => row.CountryId.HasValue).Select(row => row.CountryId!.Value).Distinct().ToArray();
        var activeCountries = (await db.ReferenceCountries.Where(item => countryIds.Contains(item.Id) && item.IsActive).ToListAsync(ct))
            .Select(item => item.Id).ToHashSet();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var sourceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var auditRows = new List<LegacyAcademyImportRow>(rows.Length);
        var imported = 0;
        var skipped = 0;
        var quarantined = 0;

        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index];
            var code = NormalizeCode(row.Code);
            var sourceKey = SourceKey(code, index, sourceKeys);
            var rowSha = AcademyRowFingerprint(row);
            if (code is null)
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "academy.code_required", clock.UtcNow)); quarantined++; continue;
            }
            if (!IsSafeAcademyCode(code))
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "academy.code_invalid", clock.UtcNow)); quarantined++; continue;
            }
            if (!seen.Add(code))
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "academy.duplicate_source_code", clock.UtcNow)); quarantined++; continue;
            }
            if (!string.IsNullOrWhiteSpace(row.LogoPath) || !string.IsNullOrWhiteSpace(row.BannerPath))
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "academy.media_requires_managed_media_migration", clock.UtcNow)); quarantined++; continue;
            }
            if (row.OwnerUserId == Guid.Empty || !activeOwners.Contains(row.OwnerUserId))
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "academy.owner_resolution_required", clock.UtcNow)); quarantined++; continue;
            }
            if (!row.CountryId.HasValue || !activeCountries.Contains(row.CountryId.Value))
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "academy.country_resolution_required", clock.UtcNow)); quarantined++; continue;
            }
            if (existingAcademies.TryGetValue(code, out var existingAcademy))
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Skipped, existingAcademy.Id, "academy.already_exists", clock.UtcNow)); skipped++; continue;
            }

            try
            {
                var academy = Academy.Create(code, row.Name ?? string.Empty, row.Description, row.OwnerUserId, row.CountryId, row.WebsiteUrl, row.MobilePhone, null, null, clock.UtcNow);
                db.Academies.Add(academy);
                existingAcademies.Add(code, academy);
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Imported, academy.Id, string.Empty, clock.UtcNow)); imported++;
            }
            catch (DomainException exception)
            {
                auditRows.Add(LegacyAcademyImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, exception.Code, clock.UtcNow)); quarantined++;
            }
        }

        batch.Complete(imported, skipped, quarantined, clock.UtcNow);
        db.LegacyAcademyImportBatches.Add(batch);
        db.LegacyAcademyImportRows.AddRange(auditRows);
        if (preview)
        {
            var planned = Map(batch, auditRows);
            db.ChangeTracker.Clear();
            return planned;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(batch, auditRows);
    }

    public async Task<IReadOnlyCollection<LegacyAcademyImportBatchDto>> ListAcademyBatchesAsync(CancellationToken ct)
    {
        var batches = await db.LegacyAcademyImportBatches.AsNoTracking().OrderByDescending(item => item.BatchOrder).Take(100).ToListAsync(ct);
        var batchIds = batches.Select(item => item.Id).ToArray();
        var rows = await db.LegacyAcademyImportRows.AsNoTracking().Where(item => batchIds.Contains(item.BatchId)).OrderBy(item => item.RowOrder).ToListAsync(ct);
        return batches.Select(batch => Map(batch, rows.Where(row => row.BatchId == batch.Id))).ToArray();
    }

    public async Task<LegacyImportActivationPreviewDto> PreviewAcademyBatchActivationAsync(Guid batchId, string action, CancellationToken ct)
    {
        var revert = ParseActivationAction(action);
        var batch = await db.LegacyAcademyImportBatches.AsNoTracking().SingleOrDefaultAsync(item => item.Id == batchId, ct)
            ?? throw new DomainException("legacy_import.batch_not_found", "The academy import batch was not found.");
        var academyIds = await db.LegacyAcademyImportRows.AsNoTracking()
            .Where(item => item.BatchId == batchId && item.Disposition == LegacyImportRowDisposition.Imported && item.TargetAcademyId.HasValue)
            .Select(item => item.TargetAcademyId!.Value).Distinct().ToArrayAsync(ct);
        var existing = academyIds.Length == 0 ? 0 : await db.Academies.CountAsync(item => academyIds.Contains(item.Id), ct);
        var courseDependencies = revert && academyIds.Length > 0 ? await db.AcademyCourses.CountAsync(item => academyIds.Contains(item.AcademyId), ct) : 0;
        var blockers = new List<string>();
        if (existing != academyIds.Length) blockers.Add($"academy.destination_missing:{academyIds.Length - existing}");
        if (courseDependencies > 0) blockers.Add($"academy.course_dependencies:{courseDependencies}");
        return ActivationPreview("academies", batchId, revert, batch.IsReverted, academyIds.Length, blockers);
    }

    public Task<LegacyAcademyImportBatchDto> RevertAcademyBatchAsync(Guid batchId, Guid actor, CancellationToken ct) => ChangeAcademyBatchActivationAsync(batchId, actor, true, ct);

    public Task<LegacyAcademyImportBatchDto> RestoreAcademyBatchAsync(Guid batchId, Guid actor, CancellationToken ct) => ChangeAcademyBatchActivationAsync(batchId, actor, false, ct);

    private async Task<LegacyAcademyImportBatchDto> ChangeAcademyBatchActivationAsync(Guid batchId, Guid actor, bool revert, CancellationToken ct)
    {
        await using IDbContextTransaction? transaction = db.Database.IsSqlServer()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        var batch = await db.LegacyAcademyImportBatches.SingleOrDefaultAsync(item => item.Id == batchId, ct)
            ?? throw new DomainException("legacy_import.batch_not_found", "The academy import batch was not found.");
        var rows = await db.LegacyAcademyImportRows.Where(item => item.BatchId == batchId).OrderBy(item => item.RowOrder).ToListAsync(ct);
        if (revert == batch.IsReverted)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return Map(batch, rows);
        }
        var academyIds = rows.Where(item => item.Disposition == LegacyImportRowDisposition.Imported && item.TargetAcademyId.HasValue)
            .Select(item => item.TargetAcademyId!.Value).Distinct().ToArray();
        if (revert && academyIds.Length > 0 && await db.AcademyCourses.AnyAsync(item => academyIds.Contains(item.AcademyId), ct))
            throw new DomainException("legacy_import.rollback_has_dependents", "The academy batch cannot be reverted because an imported academy already has courses.");
        var academies = academyIds.Length == 0 ? new List<Academy>() : await db.Academies.Where(item => academyIds.Contains(item.Id)).ToListAsync(ct);
        if (academies.Count != academyIds.Length)
            throw new DomainException("legacy_import.rollback_target_missing", "The academy batch cannot be changed because an imported destination is missing.");
        foreach (var academy in academies) academy.SetActive(!revert, clock.UtcNow);
        if (revert) batch.Revert(actor, clock.UtcNow); else batch.Restore(actor, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(batch, rows);
    }

    public Task<LegacyCourseImportBatchDto> ImportCoursesAsync(ImportLegacyCoursesRequest request, Guid actor, CancellationToken ct) => RetrySqlDeadlockAsync(() => ImportCoursesCoreAsync(request, actor, ct), ct);
    public async Task<LegacyImportPreviewDto> PreviewCoursesAsync(ImportLegacyCoursesRequest request, Guid actor, CancellationToken ct) =>
        ToPreview("courses", await RetrySqlDeadlockAsync(() => ImportCoursesCoreAsync(request, actor, ct, preview: true), ct));

    private async Task<LegacyCourseImportBatchDto> ImportCoursesCoreAsync(ImportLegacyCoursesRequest request, Guid actor, CancellationToken ct, bool preview = false)
    {
        var rows = request.Rows?.ToArray() ?? [];
        if (rows.Length is < 1 or > 10_000) throw new DomainException("legacy_import.invalid_rows", "An import batch must contain between one and ten thousand rows.");
        var sourceLabel = (request.SourceLabel ?? string.Empty).Trim(); var contentSha256 = CourseBatchFingerprint(sourceLabel, rows);
        await using IDbContextTransaction? transaction = db.Database.IsSqlServer() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var existing = await db.LegacyCourseImportBatches.SingleOrDefaultAsync(item => item.MappingReviewId == request.MappingReviewId && item.ContentSha256 == contentSha256, ct);
        if (existing is not null)
        {
            var existingRows = await db.LegacyCourseImportRows.Where(item => item.BatchId == existing.Id).OrderBy(item => item.RowOrder).ToListAsync(ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return Map(existing, existingRows);
        }
        var review = await db.LegacyXmlTableMappingReviews.SingleOrDefaultAsync(item => item.Id == request.MappingReviewId, ct) ?? throw new DomainException("legacy_import.mapping_review_not_found", "The approved course mapping review was not found.");
        var staging = await db.LegacyXmlStagingRecords.SingleOrDefaultAsync(item => item.Id == review.StagingId, ct) ?? throw new DomainException("legacy_import.staging_not_found", "The reviewed staging record was not found.");
        ValidateCourseReview(review, staging);
        var batch = LegacyCourseImportBatch.Create(review.Id, review.ContentSha256, actor, sourceLabel, contentSha256, rows.Length, clock.UtcNow);
        var academyIds = rows.Where(row => row.AcademyId != Guid.Empty).Select(row => row.AcademyId).Distinct().ToArray();
        var activeAcademies = (await db.Academies.Where(item => academyIds.Contains(item.Id) && item.IsActive).ToListAsync(ct)).Select(item => item.Id).ToHashSet();
        var existingCourses = (await db.AcademyCourses.Where(item => academyIds.Contains(item.AcademyId)).ToListAsync(ct)).ToDictionary(item => CourseKey(item.AcademyId, item.Code), StringComparer.OrdinalIgnoreCase);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var sourceKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var auditRows = new List<LegacyCourseImportRow>(rows.Length); var imported = 0; var skipped = 0; var quarantined = 0;
        for (var index = 0; index < rows.Length; index++)
        {
            var row = rows[index]; var code = NormalizeCode(row.Code); var sourceKey = SourceKey(code, index, sourceKeys); var rowSha = CourseRowFingerprint(row);
            if (code is null) { auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "course.code_required", clock.UtcNow)); quarantined++; continue; }
            if (!IsSafeAcademyCode(code)) { auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "course.code_invalid", clock.UtcNow)); quarantined++; continue; }
            if (row.AcademyId == Guid.Empty || !activeAcademies.Contains(row.AcademyId)) { auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "course.academy_resolution_required", clock.UtcNow)); quarantined++; continue; }
            var key = CourseKey(row.AcademyId, code);
            if (!seen.Add(key)) { auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "course.duplicate_source_code", clock.UtcNow)); quarantined++; continue; }
            if (!string.IsNullOrWhiteSpace(row.ImagePath) || !string.IsNullOrWhiteSpace(row.BannerPath)) { auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, "course.media_requires_managed_media_migration", clock.UtcNow)); quarantined++; continue; }
            if (existingCourses.TryGetValue(key, out var existingCourse)) { auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Skipped, existingCourse.Id, "course.already_exists", clock.UtcNow)); skipped++; continue; }
            try { var course = AcademyCourse.Create(row.AcademyId, code, row.Name ?? string.Empty, row.Description, clock.UtcNow); db.AcademyCourses.Add(course); existingCourses.Add(key, course); auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Imported, course.Id, string.Empty, clock.UtcNow)); imported++; }
            catch (DomainException exception) { auditRows.Add(LegacyCourseImportRow.Create(batch.Id, sourceKey, rowSha, LegacyImportRowDisposition.Quarantined, null, exception.Code, clock.UtcNow)); quarantined++; }
        }
        batch.Complete(imported, skipped, quarantined, clock.UtcNow); db.LegacyCourseImportBatches.Add(batch); db.LegacyCourseImportRows.AddRange(auditRows);
        if (preview) { var planned = Map(batch, auditRows); db.ChangeTracker.Clear(); return planned; }
        await db.SaveChangesAsync(ct); if (transaction is not null) await transaction.CommitAsync(ct); return Map(batch, auditRows);
    }

    public async Task<IReadOnlyCollection<LegacyCourseImportBatchDto>> ListCourseBatchesAsync(CancellationToken ct)
    {
        var batches = await db.LegacyCourseImportBatches.AsNoTracking().OrderByDescending(item => item.BatchOrder).Take(100).ToListAsync(ct); var batchIds = batches.Select(item => item.Id).ToArray(); var rows = await db.LegacyCourseImportRows.AsNoTracking().Where(item => batchIds.Contains(item.BatchId)).OrderBy(item => item.RowOrder).ToListAsync(ct); return batches.Select(batch => Map(batch, rows.Where(row => row.BatchId == batch.Id))).ToArray();
    }
    public async Task<LegacyImportActivationPreviewDto> PreviewCourseBatchActivationAsync(Guid batchId, string action, CancellationToken ct)
    {
        var revert = ParseActivationAction(action);
        var batch = await db.LegacyCourseImportBatches.AsNoTracking().SingleOrDefaultAsync(item => item.Id == batchId, ct)
            ?? throw new DomainException("legacy_import.batch_not_found", "The course import batch was not found.");
        var courseIds = await db.LegacyCourseImportRows.AsNoTracking()
            .Where(item => item.BatchId == batchId && item.Disposition == LegacyImportRowDisposition.Imported && item.TargetCourseId.HasValue)
            .Select(item => item.TargetCourseId!.Value).Distinct().ToArrayAsync(ct);
        var existing = courseIds.Length == 0 ? 0 : await db.AcademyCourses.CountAsync(item => courseIds.Contains(item.Id), ct);
        var offeringDependencies = revert && courseIds.Length > 0 ? await db.CourseOfferings.CountAsync(item => courseIds.Contains(item.CourseId), ct) : 0;
        var blockers = new List<string>();
        if (existing != courseIds.Length) blockers.Add($"course.destination_missing:{courseIds.Length - existing}");
        if (offeringDependencies > 0) blockers.Add($"course.offering_dependencies:{offeringDependencies}");
        return ActivationPreview("courses", batchId, revert, batch.IsReverted, courseIds.Length, blockers);
    }
    public Task<LegacyCourseImportBatchDto> RevertCourseBatchAsync(Guid batchId, Guid actor, CancellationToken ct) => ChangeCourseBatchActivationAsync(batchId, actor, true, ct);
    public Task<LegacyCourseImportBatchDto> RestoreCourseBatchAsync(Guid batchId, Guid actor, CancellationToken ct) => ChangeCourseBatchActivationAsync(batchId, actor, false, ct);
    private async Task<LegacyCourseImportBatchDto> ChangeCourseBatchActivationAsync(Guid batchId, Guid actor, bool revert, CancellationToken ct)
    {
        await using IDbContextTransaction? transaction = db.Database.IsSqlServer() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var batch = await db.LegacyCourseImportBatches.SingleOrDefaultAsync(item => item.Id == batchId, ct) ?? throw new DomainException("legacy_import.batch_not_found", "The course import batch was not found.");
        var rows = await db.LegacyCourseImportRows.Where(item => item.BatchId == batchId).OrderBy(item => item.RowOrder).ToListAsync(ct);
        if (revert == batch.IsReverted) { if (transaction is not null) await transaction.CommitAsync(ct); return Map(batch, rows); }
        var courseIds = rows.Where(item => item.Disposition == LegacyImportRowDisposition.Imported && item.TargetCourseId.HasValue).Select(item => item.TargetCourseId!.Value).Distinct().ToArray();
        if (revert && courseIds.Length > 0 && await db.CourseOfferings.AnyAsync(item => courseIds.Contains(item.CourseId), ct)) throw new DomainException("legacy_import.rollback_has_dependents", "The course batch cannot be reverted because an imported course already has offerings.");
        var courses = courseIds.Length == 0 ? new List<AcademyCourse>() : await db.AcademyCourses.Where(item => courseIds.Contains(item.Id)).ToListAsync(ct);
        if (courses.Count != courseIds.Length) throw new DomainException("legacy_import.rollback_target_missing", "The course batch cannot be changed because an imported destination is missing.");
        foreach (var course in courses) course.SetActive(!revert); if (revert) batch.Revert(actor, clock.UtcNow); else batch.Restore(actor, clock.UtcNow); await db.SaveChangesAsync(ct); if (transaction is not null) await transaction.CommitAsync(ct); return Map(batch, rows);
    }

    private async Task<LegacyCountryImportBatchDto> ChangeCountryBatchActivationAsync(Guid batchId, Guid actor, bool revert, CancellationToken ct)
    {
        await using IDbContextTransaction? transaction = db.Database.IsSqlServer()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        var batch = await db.LegacyCountryImportBatches.SingleOrDefaultAsync(item => item.Id == batchId, ct)
            ?? throw new DomainException("legacy_import.batch_not_found", "The country import batch was not found.");
        var rows = await db.LegacyCountryImportRows.Where(item => item.BatchId == batchId).OrderBy(item => item.RowOrder).ToListAsync(ct);
        if (revert == batch.IsReverted)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return Map(batch, rows);
        }

        var countryIds = rows.Where(item => item.Disposition == LegacyImportRowDisposition.Imported && item.TargetCountryId.HasValue)
            .Select(item => item.TargetCountryId!.Value).Distinct().ToArray();
        if (revert && countryIds.Length > 0 && await db.Academies.AnyAsync(item => item.CountryId.HasValue && countryIds.Contains(item.CountryId.Value), ct))
            throw new DomainException("legacy_import.rollback_has_dependents", "The country batch cannot be reverted because an academy already references one of its countries.");
        var countries = countryIds.Length == 0
            ? new List<ReferenceCountry>()
            : await db.ReferenceCountries.Where(item => countryIds.Contains(item.Id)).ToListAsync(ct);
        if (countries.Count != countryIds.Length)
            throw new DomainException("legacy_import.rollback_target_missing", "The country batch cannot be changed because an imported destination is missing.");

        foreach (var country in countries) country.SetActive(!revert);
        if (revert) batch.Revert(actor, clock.UtcNow); else batch.Restore(actor, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(batch, rows);
    }

    private static void ValidateCountryReview(LegacyXmlTableMappingReview review, LegacyXmlStagingRecord staging)
    {
        if (!review.IsApproved || review.TableId != "Pais" || staging.IsQuarantined || staging.Kind != "Table" || review.ContentSha256 != staging.ContentSha256)
            throw new DomainException("legacy_import.mapping_not_approved", "An approved, non-quarantined Pais table mapping is required before country import.");
        var fields = JsonSerializer.Deserialize<LegacyXmlTableFieldReviewRequest[]>(review.MappingJson) ?? [];
        var bySource = fields.ToDictionary(item => item.SourceId, StringComparer.OrdinalIgnoreCase);
        if (!bySource.TryGetValue("Codigo", out var code) || code.Disposition != "Mapped" || code.TargetField != "Code" ||
            !bySource.TryGetValue("Nombre", out var name) || name.Disposition != "Mapped" || name.TargetField != "Name" ||
            bySource.Values.Any(item => item.Disposition == "Mapped" && item.SourceId is not ("Codigo" or "Nombre")))
            throw new DomainException("legacy_import.country_mapping_incomplete", "Pais must map Codigo to Code and Nombre to Name; media remains manual until managed storage is approved.");
    }

    private static void ValidateAcademyReview(LegacyXmlTableMappingReview review, LegacyXmlStagingRecord staging)
    {
        if (!review.IsApproved || review.TableId != "ACAAcademia" || staging.IsQuarantined || staging.Kind != "Table" || review.ContentSha256 != staging.ContentSha256)
            throw new DomainException("legacy_import.mapping_not_approved", "An approved, non-quarantined ACAAcademia table mapping is required before academy import.");
        var fields = JsonSerializer.Deserialize<LegacyXmlTableFieldReviewRequest[]>(review.MappingJson) ?? [];
        var bySource = fields.ToDictionary(item => item.SourceId, StringComparer.OrdinalIgnoreCase);
        var hasCode = bySource.TryGetValue("Codigo", out var code) && code.Disposition == "Mapped" && code.TargetField == "Code";
        var hasName = bySource.TryGetValue("Nombre", out var name) && name.Disposition == "Mapped" && name.TargetField == "Name";
        var descriptionIsSafe = !bySource.TryGetValue("Descripcion", out var description)
            || (description.Disposition == "Mapped" && description.TargetField == "Description")
            || description.Disposition is "Ignored" or "ManualReview";
        var referencesAreResolvedManually = bySource.TryGetValue("Pais", out var country) && country.Disposition == "ManualReview" &&
            bySource.TryGetValue("Propietario", out var owner) && owner.Disposition == "ManualReview";
        var unsafeFieldWasMapped = bySource.Values.Any(item => item.Disposition == "Mapped" && item.SourceId is not ("Codigo" or "Nombre" or "Descripcion"));
        if (!hasCode || !hasName || !descriptionIsSafe || !referencesAreResolvedManually || unsafeFieldWasMapped)
            throw new DomainException("legacy_import.academy_mapping_incomplete", "ACAAcademia must map only Codigo, Nombre and optionally Descripcion; country and owner require explicit local resolution and media/account data stays manual.");
    }

    private static void ValidateCourseReview(LegacyXmlTableMappingReview review, LegacyXmlStagingRecord staging)
    {
        if (!review.IsApproved || review.TableId != "ACACurso" || staging.IsQuarantined || staging.Kind != "Table" || review.ContentSha256 != staging.ContentSha256) throw new DomainException("legacy_import.mapping_not_approved", "An approved, non-quarantined ACACurso table mapping is required before course import.");
        var fields = JsonSerializer.Deserialize<LegacyXmlTableFieldReviewRequest[]>(review.MappingJson) ?? []; var bySource = fields.ToDictionary(item => item.SourceId, StringComparer.OrdinalIgnoreCase);
        var hasCode = bySource.TryGetValue("Codigo", out var code) && code.Disposition == "Mapped" && code.TargetField == "Code"; var hasName = bySource.TryGetValue("Nombre", out var name) && name.Disposition == "Mapped" && name.TargetField == "Name";
        var descriptionIsSafe = !bySource.TryGetValue("Descripcion", out var description) || (description.Disposition == "Mapped" && description.TargetField == "Description") || description.Disposition is "Ignored" or "ManualReview";
        var academyIsManual = bySource.TryGetValue("ACAAcademia", out var academy) && academy.Disposition == "ManualReview";
        var unsafeFieldWasMapped = bySource.Values.Any(item => item.Disposition == "Mapped" && item.SourceId is not ("Codigo" or "Nombre" or "Descripcion"));
        if (!hasCode || !hasName || !descriptionIsSafe || !academyIsManual || unsafeFieldWasMapped) throw new DomainException("legacy_import.course_mapping_incomplete", "ACACurso must map only Codigo, Nombre and optionally Descripcion; academy and media require explicit local resolution or managed migration.");
    }

    private static LegacyCountryImportBatchDto Map(LegacyCountryImportBatch batch, IEnumerable<LegacyCountryImportRow>? rows = null) => new(
        batch.Id, batch.MappingReviewId, batch.SourceLabel, batch.ContentSha256, batch.TotalRows, batch.ImportedRows, batch.SkippedRows, batch.QuarantinedRows, batch.CreatedAtUtc, batch.BatchOrder, batch.CompletedAtUtc,
        batch.RevertedByUserId, batch.RevertedAtUtc, batch.RestoredByUserId, batch.RestoredAtUtc, batch.LifecycleState.ToString(), batch.IsReverted,
        (rows ?? []).Select(row => new LegacyCountryImportRowDto(row.SourceKey, row.Disposition.ToString(), row.TargetCountryId, row.Reason, row.RowOrder)).ToArray(), batch.MappingReviewContentSha256, batch.MappingReviewTableId);

    private static LegacyAcademyImportBatchDto Map(LegacyAcademyImportBatch batch, IEnumerable<LegacyAcademyImportRow>? rows = null) => new(
        batch.Id, batch.MappingReviewId, batch.SourceLabel, batch.ContentSha256, batch.TotalRows, batch.ImportedRows, batch.SkippedRows, batch.QuarantinedRows, batch.CreatedAtUtc, batch.BatchOrder, batch.CompletedAtUtc,
        batch.RevertedByUserId, batch.RevertedAtUtc, batch.RestoredByUserId, batch.RestoredAtUtc, batch.LifecycleState.ToString(), batch.IsReverted,
        (rows ?? []).Select(row => new LegacyAcademyImportRowDto(row.SourceKey, row.Disposition.ToString(), row.TargetAcademyId, row.Reason, row.RowOrder)).ToArray(), batch.MappingReviewContentSha256, batch.MappingReviewTableId);

    private static LegacyCourseImportBatchDto Map(LegacyCourseImportBatch batch, IEnumerable<LegacyCourseImportRow>? rows = null) => new(batch.Id, batch.MappingReviewId, batch.SourceLabel, batch.ContentSha256, batch.TotalRows, batch.ImportedRows, batch.SkippedRows, batch.QuarantinedRows, batch.CreatedAtUtc, batch.BatchOrder, batch.CompletedAtUtc, batch.RevertedByUserId, batch.RevertedAtUtc, batch.RestoredByUserId, batch.RestoredAtUtc, batch.LifecycleState.ToString(), batch.IsReverted, (rows ?? []).Select(row => new LegacyCourseImportRowDto(row.SourceKey, row.Disposition.ToString(), row.TargetCourseId, row.Reason, row.RowOrder)).ToArray(), batch.MappingReviewContentSha256, batch.MappingReviewTableId);
    private static LegacyImportPreviewDto ToPreview(string resource, LegacyCountryImportBatchDto batch) => new(resource, batch.SourceLabel, batch.ContentSha256, batch.TotalRows, batch.ImportedRows, batch.SkippedRows, batch.QuarantinedRows, batch.Rows.Select(row => new LegacyImportPreviewRowDto(row.SourceKey, row.Disposition, row.Reason)).ToArray());
    private static LegacyImportPreviewDto ToPreview(string resource, LegacyAcademyImportBatchDto batch) => new(resource, batch.SourceLabel, batch.ContentSha256, batch.TotalRows, batch.ImportedRows, batch.SkippedRows, batch.QuarantinedRows, batch.Rows.Select(row => new LegacyImportPreviewRowDto(row.SourceKey, row.Disposition, row.Reason)).ToArray());
    private static LegacyImportPreviewDto ToPreview(string resource, LegacyCourseImportBatchDto batch) => new(resource, batch.SourceLabel, batch.ContentSha256, batch.TotalRows, batch.ImportedRows, batch.SkippedRows, batch.QuarantinedRows, batch.Rows.Select(row => new LegacyImportPreviewRowDto(row.SourceKey, row.Disposition, row.Reason)).ToArray());

    private static string? NormalizeCode(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    private static bool ParseActivationAction(string? action) => (action ?? string.Empty).Trim().ToLowerInvariant() switch
    {
        "revert" => true,
        "restore" => false,
        _ => throw new DomainException("legacy_import.invalid_activation_action", "Activation action must be revert or restore.")
    };
    private static LegacyImportActivationPreviewDto ActivationPreview(string resource, Guid batchId, bool revert, bool isReverted, int destinationCount, List<string> blockers) =>
        new(resource, batchId, revert ? "revert" : "restore", isReverted == revert, blockers.Count == 0, destinationCount, blockers);
    private static bool IsSafeCode(string code) => code.Length <= 30 && code.All(character => char.IsLetterOrDigit(character) || character is '-' or '_');
    private static bool IsSafeAcademyCode(string code) => code.Length <= 80 && code.All(character => char.IsLetterOrDigit(character) || character is '-' or '_');
    private static string CourseKey(Guid academyId, string code) => $"{academyId:N}:{code}";
    private static string SourceKey(string? code, int index, HashSet<string> sourceKeys)
    {
        var baseKey = code ?? $"row-{index + 1:D6}";
        var candidate = baseKey;
        var suffix = 2;
        while (!sourceKeys.Add(candidate)) candidate = $"{baseKey}#{suffix++}";
        return candidate;
    }
    private static string RowFingerprint(LegacyCountryImportRowRequest row) => Sha256(JsonSerializer.Serialize(new { code = NormalizeCode(row.Code), name = (row.Name ?? string.Empty).Trim(), flagImagePath = (row.FlagImagePath ?? string.Empty).Trim() }));
    private static string BatchFingerprint(string sourceLabel, IReadOnlyCollection<LegacyCountryImportRowRequest> rows) => Sha256(JsonSerializer.Serialize(new { sourceLabel, rows = rows.Select(row => new { code = NormalizeCode(row.Code), name = (row.Name ?? string.Empty).Trim(), flagImagePath = (row.FlagImagePath ?? string.Empty).Trim() }).OrderBy(row => row.code).ThenBy(row => row.name).ThenBy(row => row.flagImagePath) }));
    private static string AcademyRowFingerprint(LegacyAcademyImportRowRequest row) => Sha256(JsonSerializer.Serialize(new { code = NormalizeCode(row.Code), name = (row.Name ?? string.Empty).Trim(), description = (row.Description ?? string.Empty).Trim(), ownerUserId = row.OwnerUserId, countryId = row.CountryId, websiteUrl = (row.WebsiteUrl ?? string.Empty).Trim(), mobilePhone = (row.MobilePhone ?? string.Empty).Trim(), logoPath = (row.LogoPath ?? string.Empty).Trim(), bannerPath = (row.BannerPath ?? string.Empty).Trim() }));
    private static string AcademyBatchFingerprint(string sourceLabel, IReadOnlyCollection<LegacyAcademyImportRowRequest> rows) => Sha256(JsonSerializer.Serialize(new { sourceLabel, rows = rows.Select(row => new { code = NormalizeCode(row.Code), name = (row.Name ?? string.Empty).Trim(), description = (row.Description ?? string.Empty).Trim(), ownerUserId = row.OwnerUserId, countryId = row.CountryId, websiteUrl = (row.WebsiteUrl ?? string.Empty).Trim(), mobilePhone = (row.MobilePhone ?? string.Empty).Trim(), logoPath = (row.LogoPath ?? string.Empty).Trim(), bannerPath = (row.BannerPath ?? string.Empty).Trim() }).OrderBy(row => row.code).ThenBy(row => row.name).ThenBy(row => row.ownerUserId) }));
    private static string CourseRowFingerprint(LegacyCourseImportRowRequest row) => Sha256(JsonSerializer.Serialize(new { code = NormalizeCode(row.Code), name = (row.Name ?? string.Empty).Trim(), description = (row.Description ?? string.Empty).Trim(), academyId = row.AcademyId, imagePath = (row.ImagePath ?? string.Empty).Trim(), bannerPath = (row.BannerPath ?? string.Empty).Trim() }));
    private static string CourseBatchFingerprint(string sourceLabel, IReadOnlyCollection<LegacyCourseImportRowRequest> rows) => Sha256(JsonSerializer.Serialize(new { sourceLabel, rows = rows.Select(row => new { code = NormalizeCode(row.Code), name = (row.Name ?? string.Empty).Trim(), description = (row.Description ?? string.Empty).Trim(), academyId = row.AcademyId, imagePath = (row.ImagePath ?? string.Empty).Trim(), bannerPath = (row.BannerPath ?? string.Empty).Trim() }).OrderBy(row => row.academyId).ThenBy(row => row.code).ThenBy(row => row.name) }));
    private static string Sha256(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
