using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController, Authorize, Route("api/v1/studies")]
public sealed class StudiesController(IStudyService service) : ControllerBase
{
    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
    [HttpGet("public"), AllowAnonymous] public Task<IReadOnlyCollection<StudyDto>> Public(CancellationToken ct) => service.ListPublicAsync(ct);
    [HttpGet("public/discover"), AllowAnonymous]
    public Task<PublicStudyPageDto> Discover([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 12, CancellationToken ct = default) =>
        service.SearchPublicAsync(new PublicStudySearchQueryDto(search, page, pageSize), ct);
    [HttpGet("{studyId:guid}"), AllowAnonymous] public Task<StudyDto> Get(Guid studyId, CancellationToken ct) => service.GetAsync(studyId, User.Identity?.IsAuthenticated == true ? Actor() : null, ct);
    [HttpGet("mine"), Authorize] public Task<IReadOnlyCollection<StudyDto>> Mine(CancellationToken ct) => service.ListMineAsync(Actor(), ct);
    [HttpGet("shared"), Authorize] public Task<IReadOnlyCollection<StudyDto>> Shared(CancellationToken ct) => service.ListSharedWithMeAsync(Actor(), ct);
    [HttpPost, Authorize] public Task<StudyDto> Create(SaveStudyRequest request, CancellationToken ct) => service.CreateAsync(request, Actor(), ct);
    [HttpPut("{studyId:guid}"), Authorize] public Task<StudyDto> Update(Guid studyId, SaveStudyRequest request, CancellationToken ct) => service.UpdateAsync(studyId, request, Actor(), ct);
    [HttpGet("{studyId:guid}/guests"), Authorize] public Task<IReadOnlyCollection<StudyGuestDto>> Guests(Guid studyId, CancellationToken ct) => service.ListGuestsAsync(studyId, Actor(), ct);
    [HttpPost("{studyId:guid}/guests"), Authorize] public Task<IReadOnlyCollection<StudyGuestDto>> GrantGuest(Guid studyId, SaveStudyGuestRequest request, CancellationToken ct) => service.GrantGuestAsync(studyId, request, Actor(), ct);
    [HttpDelete("{studyId:guid}/guests/{guestUserId:guid}"), Authorize]
    public async Task<IActionResult> RevokeGuest(Guid studyId, Guid guestUserId, CancellationToken ct)
    {
        await service.RevokeGuestAsync(studyId, guestUserId, Actor(), ct);
        return NoContent();
    }
    [HttpGet("{studyId:guid}/share-links"), Authorize] public Task<IReadOnlyCollection<StudyShareLinkDto>> ShareLinks(Guid studyId, CancellationToken ct) => service.ListShareLinksAsync(studyId, Actor(), ct);
    [HttpPost("{studyId:guid}/share-links"), Authorize] public Task<CreatedStudyShareLinkDto> CreateShareLink(Guid studyId, CreateStudyShareLinkRequest request, CancellationToken ct) => service.CreateShareLinkAsync(studyId, request, Actor(), ct);
    [HttpDelete("{studyId:guid}/share-links/{linkId:guid}"), Authorize] public async Task<IActionResult> RevokeShareLink(Guid studyId, Guid linkId, CancellationToken ct) { await service.RevokeShareLinkAsync(studyId, linkId, Actor(), ct); return NoContent(); }
    [HttpGet("shared/{token}"), AllowAnonymous] public Task<StudyDto> SharedByLink(string token, CancellationToken ct) => service.GetByShareTokenAsync(token, ct);
    [HttpPost("{studyId:guid}/chapters"), Authorize] public Task<StudyDto> Chapter(Guid studyId, SaveStudyChapterRequest request, CancellationToken ct) => service.AddChapterAsync(studyId, request, Actor(), ct);
    [HttpPut("{studyId:guid}/chapters/{chapterId:guid}"), Authorize] public Task<StudyDto> UpdateChapter(Guid studyId, Guid chapterId, SaveStudyChapterRequest request, CancellationToken ct) => service.UpdateChapterAsync(studyId, chapterId, request, Actor(), ct);
    [HttpDelete("{studyId:guid}/chapters/{chapterId:guid}"), Authorize] public Task<StudyDto> DeleteChapter(Guid studyId, Guid chapterId, CancellationToken ct) => service.DeleteChapterAsync(studyId, chapterId, Actor(), ct);
    [HttpPost("{studyId:guid}/chapters/{chapterId:guid}/variations"), Authorize] public Task<StudyDto> AddVariation(Guid studyId, Guid chapterId, SaveStudyVariationRequest request, CancellationToken ct) => service.AddVariationAsync(studyId, chapterId, request, Actor(), ct);
    [HttpPut("{studyId:guid}/chapters/{chapterId:guid}/variations/{variationId:guid}"), Authorize] public Task<StudyDto> UpdateVariation(Guid studyId, Guid chapterId, Guid variationId, SaveStudyVariationRequest request, CancellationToken ct) => service.UpdateVariationAsync(studyId, chapterId, variationId, request, Actor(), ct);
    [HttpDelete("{studyId:guid}/chapters/{chapterId:guid}/variations/{variationId:guid}"), Authorize] public Task<StudyDto> DeleteVariation(Guid studyId, Guid chapterId, Guid variationId, CancellationToken ct) => service.DeleteVariationAsync(studyId, chapterId, variationId, Actor(), ct);
}
