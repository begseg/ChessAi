using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IStudyService
{
    Task<IReadOnlyCollection<StudyDto>> ListPublicAsync(CancellationToken ct);
    Task<PublicStudyPageDto> SearchPublicAsync(PublicStudySearchQueryDto query, CancellationToken ct);
    Task<IReadOnlyCollection<StudyDto>> ListMineAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyCollection<StudyDto>> ListSharedWithMeAsync(Guid userId, CancellationToken ct);
    Task<StudyDto> GetAsync(Guid studyId, Guid? viewerUserId, CancellationToken ct);
    Task<StudyDto> CreateAsync(SaveStudyRequest request, Guid ownerUserId, CancellationToken ct);
    Task<StudyDto> UpdateAsync(Guid studyId, SaveStudyRequest request, Guid ownerUserId, CancellationToken ct);
    Task<IReadOnlyCollection<StudyGuestDto>> ListGuestsAsync(Guid studyId, Guid ownerUserId, CancellationToken ct);
    Task<IReadOnlyCollection<StudyGuestDto>> GrantGuestAsync(Guid studyId, SaveStudyGuestRequest request, Guid ownerUserId, CancellationToken ct);
    Task RevokeGuestAsync(Guid studyId, Guid guestUserId, Guid ownerUserId, CancellationToken ct);
    Task<IReadOnlyCollection<StudyShareLinkDto>> ListShareLinksAsync(Guid studyId, Guid ownerUserId, CancellationToken ct);
    Task<CreatedStudyShareLinkDto> CreateShareLinkAsync(Guid studyId, CreateStudyShareLinkRequest request, Guid ownerUserId, CancellationToken ct);
    Task RevokeShareLinkAsync(Guid studyId, Guid linkId, Guid ownerUserId, CancellationToken ct);
    Task<StudyDto> GetByShareTokenAsync(string token, CancellationToken ct);
    Task<StudyDto> AddChapterAsync(Guid studyId, SaveStudyChapterRequest request, Guid ownerUserId, CancellationToken ct);
    Task<StudyDto> UpdateChapterAsync(Guid studyId, Guid chapterId, SaveStudyChapterRequest request, Guid ownerUserId, CancellationToken ct);
    Task<StudyDto> DeleteChapterAsync(Guid studyId, Guid chapterId, Guid ownerUserId, CancellationToken ct);
    Task<StudyDto> AddVariationAsync(Guid studyId, Guid chapterId, SaveStudyVariationRequest request, Guid ownerUserId, CancellationToken ct);
    Task<StudyDto> UpdateVariationAsync(Guid studyId, Guid chapterId, Guid variationId, SaveStudyVariationRequest request, Guid ownerUserId, CancellationToken ct);
    Task<StudyDto> DeleteVariationAsync(Guid studyId, Guid chapterId, Guid variationId, Guid ownerUserId, CancellationToken ct);
}
