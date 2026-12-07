using Chess.Application.Abstractions;
using Chess.Application.Games;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Chess.Infrastructure.Persistence;

internal sealed class StudyService(ChessDbContext db, IClock clock, IChessRulesEngine rulesEngine) : IStudyService
{
    public async Task<IReadOnlyCollection<StudyDto>> ListPublicAsync(CancellationToken ct) => await MapAsync(db.Studies.AsNoTracking().Where(x => x.Status == PublicationStatus.Active && x.Visibility == StudyVisibility.Public), ct);
    public async Task<PublicStudyPageDto> SearchPublicAsync(PublicStudySearchQueryDto query, CancellationToken ct)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = Math.Clamp(query.PageSize, 1, 24);
        var studies = db.Studies.AsNoTracking().Where(x => x.Status == PublicationStatus.Active && x.Visibility == StudyVisibility.Public);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim();
            studies = studies.Where(x => x.Title.Contains(search) || x.Description.Contains(search) ||
                db.StudyChapters.Any(chapter => chapter.StudyId == x.Id && chapter.Name.Contains(search)));
        }
        var totalCount = await studies.CountAsync(ct);
        var items = await MapAsync(studies.OrderByDescending(x => x.CreatedAtUtc).Skip((page - 1) * pageSize).Take(pageSize), ct);
        return new PublicStudyPageDto(items, page, pageSize, totalCount);
    }
    public async Task<IReadOnlyCollection<StudyDto>> ListMineAsync(Guid userId, CancellationToken ct) => await MapAsync(db.Studies.AsNoTracking().Where(x => x.OwnerUserId == userId), ct);
    public async Task<IReadOnlyCollection<StudyDto>> ListSharedWithMeAsync(Guid userId, CancellationToken ct) => await MapAsync(
        db.Studies.AsNoTracking().Where(study => study.Visibility == StudyVisibility.Private && study.Status == PublicationStatus.Active &&
            db.StudyGuests.Any(guest => guest.StudyId == study.Id && guest.UserId == userId && guest.IsActive)), ct);
    public async Task<StudyDto> GetAsync(Guid studyId, Guid? viewerUserId, CancellationToken ct)
    {
        var study = await db.Studies.AsNoTracking().SingleOrDefaultAsync(x => x.Id == studyId, ct) ?? throw new DomainException("study.not_found", "Study was not found.");
        if (study.OwnerUserId != viewerUserId && study.Visibility is StudyVisibility.Private)
        {
            var isActiveGuest = viewerUserId.HasValue && study.Status == PublicationStatus.Active && await db.StudyGuests.AsNoTracking()
                .AnyAsync(guest => guest.StudyId == studyId && guest.UserId == viewerUserId.Value && guest.IsActive, ct);
            if (!isActiveGuest) throw new DomainException("study.not_found", "Study was not found.");
        }
        else if (study.OwnerUserId != viewerUserId && study.Status != PublicationStatus.Active) throw new DomainException("study.not_found", "Study was not found.");
        return (await MapAsync(db.Studies.AsNoTracking().Where(x => x.Id == studyId), ct)).Single();
    }
    public async Task<StudyDto> CreateAsync(SaveStudyRequest request, Guid ownerUserId, CancellationToken ct)
    {
        var study = Study.Create(ownerUserId, request.Title, request.Description, Visibility(request.Visibility), Status(request.Status), clock.UtcNow);
        db.Studies.Add(study); await db.SaveChangesAsync(ct); return await GetAsync(study.Id, ownerUserId, ct);
    }
    public async Task<StudyDto> UpdateAsync(Guid studyId, SaveStudyRequest request, Guid ownerUserId, CancellationToken ct)
    {
        var study = await OwnerAsync(studyId, ownerUserId, ct); study.Update(request.Title, request.Description, Visibility(request.Visibility), Status(request.Status)); await db.SaveChangesAsync(ct); return await GetAsync(studyId, ownerUserId, ct);
    }
    public async Task<IReadOnlyCollection<StudyGuestDto>> ListGuestsAsync(Guid studyId, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct); return await GuestsAsync(studyId, ct);
    }
    public async Task<IReadOnlyCollection<StudyGuestDto>> GrantGuestAsync(Guid studyId, SaveStudyGuestRequest request, Guid ownerUserId, CancellationToken ct)
    {
        var study = await OwnerAsync(studyId, ownerUserId, ct);
        if (study.Visibility != StudyVisibility.Private || study.Status != PublicationStatus.Active) throw new DomainException("study.guests_require_private_active", "Guests can only collaborate on an active private study.");
        if (request.UserId == ownerUserId) throw new DomainException("study.owner_cannot_be_guest", "The study owner cannot be a guest.");
        if (!await db.Users.AnyAsync(x => x.Id == request.UserId && x.IsActive, ct)) throw new DomainException("study.guest_not_found", "Guest was not found or is inactive.");
        var guest = await db.StudyGuests.SingleOrDefaultAsync(x => x.StudyId == studyId && x.UserId == request.UserId, ct);
        var role = GuestRole(request.Role);
        if (guest is null) db.StudyGuests.Add(StudyGuest.Create(studyId, request.UserId, role, clock.UtcNow)); else guest.Restore(role);
        await db.SaveChangesAsync(ct); return await GuestsAsync(studyId, ct);
    }
    public async Task RevokeGuestAsync(Guid studyId, Guid guestUserId, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct);
        var guest = await db.StudyGuests.SingleOrDefaultAsync(x => x.StudyId == studyId && x.UserId == guestUserId, ct) ?? throw new DomainException("study.guest_not_found", "Guest was not found.");
        guest.Revoke(clock.UtcNow); await db.SaveChangesAsync(ct);
    }
    public async Task<IReadOnlyCollection<StudyShareLinkDto>> ListShareLinksAsync(Guid studyId, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct);
        return await db.StudyShareLinks.AsNoTracking().Where(link => link.StudyId == studyId).OrderByDescending(link => link.CreatedAtUtc)
            .Select(link => new StudyShareLinkDto(link.Id, link.ExpiresAtUtc, link.CreatedAtUtc, link.RevokedAtUtc)).ToArrayAsync(ct);
    }
    public async Task<CreatedStudyShareLinkDto> CreateShareLinkAsync(Guid studyId, CreateStudyShareLinkRequest request, Guid ownerUserId, CancellationToken ct)
    {
        var study = await OwnerAsync(studyId, ownerUserId, ct);
        if (study.Visibility != StudyVisibility.Private || study.Status != PublicationStatus.Active) throw new DomainException("study.share_links_require_private_active", "Share links require an active private study.");
        var hours = Math.Clamp(request.ExpiresInHours, 1, 168);
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
        var link = StudyShareLink.Create(studyId, TokenHash(token), clock.UtcNow.AddHours(hours), clock.UtcNow);
        db.StudyShareLinks.Add(link); await db.SaveChangesAsync(ct);
        return new CreatedStudyShareLinkDto(link.Id, token, link.ExpiresAtUtc);
    }
    public async Task RevokeShareLinkAsync(Guid studyId, Guid linkId, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct);
        var link = await db.StudyShareLinks.SingleOrDefaultAsync(item => item.Id == linkId && item.StudyId == studyId, ct)
            ?? throw new DomainException("study.share_link_not_found", "Study share link was not found.");
        link.Revoke(clock.UtcNow); await db.SaveChangesAsync(ct);
    }
    public async Task<StudyDto> GetByShareTokenAsync(string token, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) throw new DomainException("study.not_found", "Study was not found.");
        var link = await db.StudyShareLinks.AsNoTracking().SingleOrDefaultAsync(item => item.TokenHash == TokenHash(token), ct);
        if (link is null || !link.IsActive(clock.UtcNow)) throw new DomainException("study.not_found", "Study was not found.");
        var study = await db.Studies.AsNoTracking().SingleOrDefaultAsync(item => item.Id == link.StudyId && item.Visibility == StudyVisibility.Private && item.Status == PublicationStatus.Active, ct)
            ?? throw new DomainException("study.not_found", "Study was not found.");
        return (await MapAsync(db.Studies.AsNoTracking().Where(item => item.Id == study.Id), ct)).Single();
    }
    public async Task<StudyDto> AddChapterAsync(Guid studyId, SaveStudyChapterRequest request, Guid ownerUserId, CancellationToken ct)
    {
        await EditorAsync(studyId, ownerUserId, ct);
        ValidateChapterFen(request.Fen);
        ValidateChapterPgn(request.Pgn, request.Fen);
        db.StudyChapters.Add(StudyChapter.Create(studyId, request.Name, request.Fen, request.Pgn, request.Orientation, request.SortOrder)); await SaveChapterChangesAsync(ct); return await GetAsync(studyId, ownerUserId, ct);
    }
    public async Task<StudyDto> UpdateChapterAsync(Guid studyId, Guid chapterId, SaveStudyChapterRequest request, Guid ownerUserId, CancellationToken ct)
    {
        // A collaborator may contribute a new chapter to an active private study,
        // but only its owner may alter an already published chapter. This prevents
        // a guest from silently replacing the owner's or another collaborator's work.
        await OwnerAsync(studyId, ownerUserId, ct);
        var chapter = await db.StudyChapters.SingleOrDefaultAsync(x => x.Id == chapterId && x.StudyId == studyId, ct) ?? throw new DomainException("study.chapter_not_found", "Study chapter was not found.");
        ValidateChapterFen(request.Fen);
        ValidateChapterPgn(request.Pgn, request.Fen);
        chapter.Update(request.Name, request.Fen, request.Pgn, request.Orientation, request.SortOrder);
        await SaveChapterChangesAsync(ct); return await GetAsync(studyId, ownerUserId, ct);
    }
    public async Task<StudyDto> DeleteChapterAsync(Guid studyId, Guid chapterId, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct);
        var chapter = await db.StudyChapters.SingleOrDefaultAsync(x => x.Id == chapterId && x.StudyId == studyId, ct)
            ?? throw new DomainException("study.chapter_not_found", "Study chapter was not found.");
        db.StudyChapters.Remove(chapter);
        await db.SaveChangesAsync(ct);
        return await GetAsync(studyId, ownerUserId, ct);
    }
    public async Task<StudyDto> AddVariationAsync(Guid studyId, Guid chapterId, SaveStudyVariationRequest request, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct);
        _ = await db.StudyChapters.SingleOrDefaultAsync(x => x.Id == chapterId && x.StudyId == studyId, ct) ?? throw new DomainException("study.chapter_not_found", "Study chapter was not found.");
        if (request.ParentVariationId is Guid parentId && !await db.StudyVariations.AnyAsync(x => x.Id == parentId && x.StudyChapterId == chapterId, ct)) throw new DomainException("study_variation.parent_not_found", "Parent variation was not found.");
        if (await db.StudyVariations.AnyAsync(x => x.StudyChapterId == chapterId && x.ParentVariationId == request.ParentVariationId && x.SortOrder == request.SortOrder, ct)) throw new DomainException("study_variation.order_conflict", "Another variation already uses that order below this parent.");
        ValidateChapterFen(request.Fen); ValidateChapterPgn(request.Pgn, request.Fen);
        db.StudyVariations.Add(StudyVariation.Create(chapterId, request.ParentVariationId, request.Name, request.Fen, request.Pgn, request.Orientation, request.SortOrder));
        await SaveVariationChangesAsync(ct); return await GetAsync(studyId, ownerUserId, ct);
    }
    public async Task<StudyDto> UpdateVariationAsync(Guid studyId, Guid chapterId, Guid variationId, SaveStudyVariationRequest request, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct);
        _ = await db.StudyChapters.SingleOrDefaultAsync(x => x.Id == chapterId && x.StudyId == studyId, ct) ?? throw new DomainException("study.chapter_not_found", "Study chapter was not found.");
        var variation = await db.StudyVariations.SingleOrDefaultAsync(x => x.Id == variationId && x.StudyChapterId == chapterId, ct) ?? throw new DomainException("study_variation.not_found", "Study variation was not found.");
        if (request.ParentVariationId is Guid parentId)
        {
            var parent = await db.StudyVariations.SingleOrDefaultAsync(x => x.Id == parentId && x.StudyChapterId == chapterId, ct) ?? throw new DomainException("study_variation.parent_not_found", "Parent variation was not found.");
            for (var cursor = parent; cursor.ParentVariationId is Guid cursorParentId; )
            {
                if (cursorParentId == variationId) throw new DomainException("study_variation.parent_cycle", "A variation cannot be moved below one of its descendants.");
                cursor = await db.StudyVariations.SingleAsync(x => x.Id == cursorParentId, ct);
            }
        }
        ValidateChapterFen(request.Fen); ValidateChapterPgn(request.Pgn, request.Fen);
        if (await db.StudyVariations.AnyAsync(x => x.StudyChapterId == chapterId && x.ParentVariationId == request.ParentVariationId && x.SortOrder == request.SortOrder && x.Id != variationId, ct)) throw new DomainException("study_variation.order_conflict", "Another variation already uses that order below this parent.");
        variation.Reparent(request.ParentVariationId); variation.Update(request.Name, request.Fen, request.Pgn, request.Orientation, request.SortOrder);
        await SaveVariationChangesAsync(ct); return await GetAsync(studyId, ownerUserId, ct);
    }
    public async Task<StudyDto> DeleteVariationAsync(Guid studyId, Guid chapterId, Guid variationId, Guid ownerUserId, CancellationToken ct)
    {
        await OwnerAsync(studyId, ownerUserId, ct);
        var variation = await db.StudyVariations.SingleOrDefaultAsync(x => x.Id == variationId && x.StudyChapterId == chapterId, ct) ?? throw new DomainException("study_variation.not_found", "Study variation was not found.");
        if (await db.StudyVariations.AnyAsync(x => x.ParentVariationId == variationId, ct)) throw new DomainException("study_variation.has_children", "Remove or move child variations before deleting this variation.");
        db.StudyVariations.Remove(variation); await db.SaveChangesAsync(ct); return await GetAsync(studyId, ownerUserId, ct);
    }
    private async Task<Study> OwnerAsync(Guid id, Guid owner, CancellationToken ct) => await db.Studies.SingleOrDefaultAsync(x => x.Id == id && x.OwnerUserId == owner, ct) ?? throw new DomainException("study.not_found", "Study was not found.");
    private async Task<Study> EditorAsync(Guid id, Guid userId, CancellationToken ct)
    {
        var study = await db.Studies.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new DomainException("study.not_found", "Study was not found.");
        if (study.OwnerUserId == userId) return study;
        if (study.Visibility == StudyVisibility.Private && study.Status == PublicationStatus.Active && await db.StudyGuests.AnyAsync(x => x.StudyId == id && x.UserId == userId && x.IsActive && x.Role == StudyGuestRole.Editor, ct)) return study;
        throw new DomainException("study.not_found", "Study was not found.");
    }
    private async Task<IReadOnlyCollection<StudyGuestDto>> GuestsAsync(Guid studyId, CancellationToken ct) => await (from guest in db.StudyGuests.AsNoTracking() join user in db.Users.AsNoTracking() on guest.UserId equals user.Id where guest.StudyId == studyId orderby user.DisplayName select new StudyGuestDto(guest.UserId, user.DisplayName, guest.Role.ToString(), guest.IsActive, guest.CreatedAtUtc, guest.RevokedAtUtc)).ToArrayAsync(ct);
    private static StudyGuestRole GuestRole(string value) => Enum.TryParse<StudyGuestRole>(value, true, out var role) ? role : throw new DomainException("study_guest.invalid_role", "Study guest role is invalid.");
    private static string TokenHash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim()))).ToLowerInvariant();
    private void ValidateChapterFen(string fen)
    {
        if (!rulesEngine.IsValidFen(fen?.Trim() ?? string.Empty)) throw new DomainException("study.invalid_fen", "Study chapter FEN is invalid.");
    }
    private void ValidateChapterPgn(string pgn, string fen)
    {
        if (!rulesEngine.IsValidPgn(pgn, fen)) throw new DomainException("study.invalid_pgn", "Study chapter PGN is invalid.");
    }
    private async Task SaveChapterChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (FindSqlException(exception)?.Number is 2601 or 2627)
        {
            db.ChangeTracker.Clear();
            throw new DomainException("study.chapter_order_conflict", "Another chapter already uses that order in this study.");
        }
    }
    private async Task SaveVariationChangesAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException exception) when (FindSqlException(exception)?.Number is 2601 or 2627)
        {
            db.ChangeTracker.Clear();
            throw new DomainException("study_variation.order_conflict", "Another variation already uses that order below this parent.");
        }
    }
    private static SqlException? FindSqlException(Exception exception) => exception switch
    {
        SqlException sqlException => sqlException,
        _ when exception.InnerException is not null => FindSqlException(exception.InnerException),
        _ => null
    };
    private async Task<IReadOnlyCollection<StudyDto>> MapAsync(IQueryable<Study> query, CancellationToken ct)
    {
        var studies = await query.OrderByDescending(x => x.CreatedAtUtc).ToArrayAsync(ct); var ids = studies.Select(x => x.Id).ToArray();
        var chapters = ids.Length == 0 ? [] : await db.StudyChapters.AsNoTracking().Where(x => ids.Contains(x.StudyId)).OrderBy(x => x.SortOrder).ToArrayAsync(ct);
        var chapterIds = chapters.Select(x => x.Id).ToArray();
        var variations = chapterIds.Length == 0 ? [] : await db.StudyVariations.AsNoTracking().Where(x => chapterIds.Contains(x.StudyChapterId)).OrderBy(x => x.SortOrder).ToArrayAsync(ct);
        return studies.Select(x => new StudyDto(x.Id, x.Title, x.Description, x.Visibility.ToString(), x.Status.ToString(), x.CreatedAtUtc, chapters.Where(c => c.StudyId == x.Id).Select(c => new StudyChapterDto(c.Id, c.Name, c.Fen, c.Pgn, c.Orientation, c.SortOrder, variations.Where(v => v.StudyChapterId == c.Id).Select(v => new StudyVariationDto(v.Id, v.ParentVariationId, v.Name, v.Fen, v.Pgn, v.Orientation, v.SortOrder)).ToArray())).ToArray())).ToArray();
    }
    private static StudyVisibility Visibility(string value) => Enum.TryParse<StudyVisibility>(value, true, out var visibility) ? visibility : throw new DomainException("study.invalid_visibility", "Study visibility is invalid.");
    private static PublicationStatus Status(string value) => Enum.TryParse<PublicationStatus>(value, true, out var status) ? status : throw new DomainException("study.invalid_status", "Study status is invalid.");
}
