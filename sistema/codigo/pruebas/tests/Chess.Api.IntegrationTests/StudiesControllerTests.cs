using Chess.Api.Controllers;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;

namespace Chess.Api.IntegrationTests;

public sealed class StudiesControllerTests
{
    [Fact]
    public async Task Public_ReturnsOnlyTheServicePublicContract()
    {
        var expected = new[] { new StudyDto(Guid.NewGuid(), "Apertura", "", "Public", "Active", DateTimeOffset.UtcNow, []) };
        var result = await new StudiesController(new Stub(expected)).Public(CancellationToken.None);
        Assert.Same(expected, result);
    }

    private sealed class Stub(IReadOnlyCollection<StudyDto> values) : IStudyService
    {
        public Task<IReadOnlyCollection<StudyDto>> ListPublicAsync(CancellationToken ct) => Task.FromResult(values);
        public Task<PublicStudyPageDto> SearchPublicAsync(PublicStudySearchQueryDto query, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyCollection<StudyDto>> ListMineAsync(Guid userId, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyCollection<StudyDto>> ListSharedWithMeAsync(Guid userId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> GetAsync(Guid studyId, Guid? viewerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> CreateAsync(SaveStudyRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> UpdateAsync(Guid studyId, SaveStudyRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyCollection<StudyGuestDto>> ListGuestsAsync(Guid studyId, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyCollection<StudyGuestDto>> GrantGuestAsync(Guid studyId, SaveStudyGuestRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task RevokeGuestAsync(Guid studyId, Guid guestUserId, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<IReadOnlyCollection<StudyShareLinkDto>> ListShareLinksAsync(Guid studyId, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<CreatedStudyShareLinkDto> CreateShareLinkAsync(Guid studyId, CreateStudyShareLinkRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task RevokeShareLinkAsync(Guid studyId, Guid linkId, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> GetByShareTokenAsync(string token, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> AddChapterAsync(Guid studyId, SaveStudyChapterRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> UpdateChapterAsync(Guid studyId, Guid chapterId, SaveStudyChapterRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> DeleteChapterAsync(Guid studyId, Guid chapterId, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> AddVariationAsync(Guid studyId, Guid chapterId, SaveStudyVariationRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> UpdateVariationAsync(Guid studyId, Guid chapterId, Guid variationId, SaveStudyVariationRequest request, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
        public Task<StudyDto> DeleteVariationAsync(Guid studyId, Guid chapterId, Guid variationId, Guid ownerUserId, CancellationToken ct) => throw new NotImplementedException();
    }
}
