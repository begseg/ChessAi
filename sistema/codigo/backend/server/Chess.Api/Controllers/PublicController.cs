using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/public")]
public sealed class PublicController(IPublicAcademyCatalogService academyCatalog, ChessDbContext db) : ControllerBase
{
    private static readonly string[] EnabledFeatures = ["frontoffice", "backoffice", "authentication"];

    [HttpGet("bootstrap")]
    public IActionResult Bootstrap() => Ok(new
    {
        application = "Chess Modern",
        environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production",
        features = EnabledFeatures
    });

    [HttpGet("academy-offerings")]
    public Task<IReadOnlyCollection<PublicAcademyOfferingDto>> AcademyOfferings([FromQuery] string? search, CancellationToken ct) => academyCatalog.ListOpenOfferingsAsync(search, ct);

    [HttpGet("academy-offerings/{offeringId:guid}")]
    public async Task<ActionResult<PublicAcademyOfferingDto>> AcademyOffering(Guid offeringId, CancellationToken ct)
    {
        var offering = await academyCatalog.GetOpenOfferingAsync(offeringId, ct);
        return offering is null ? NotFound() : Ok(offering);
    }

    [HttpGet("academies")]
    public Task<IReadOnlyCollection<PublicAcademyDto>> Academies([FromQuery] string? search, CancellationToken ct) => academyCatalog.ListActiveAcademiesAsync(search, Actor(), ct);

    [HttpGet("academy-directory")]
    public Task<PublicAcademyDirectoryPageDto> AcademyDirectory([FromQuery] string? search, [FromQuery] string? course, [FromQuery] bool onlyWithSeats = false, [FromQuery] string? sort = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 12, CancellationToken ct = default) => academyCatalog.SearchActiveAcademiesAsync(search, course, onlyWithSeats, sort, page, pageSize, Actor(), ct);

    [HttpGet("academies/{academyId:guid}")]
    public async Task<ActionResult<PublicAcademyDetailDto>> Academy(Guid academyId, CancellationToken ct)
    {
        var academy = await academyCatalog.GetActiveAcademyAsync(academyId, ct);
        return academy is null ? NotFound() : Ok(academy);
    }

    [HttpGet("lesson-categories")]
    public async Task<IReadOnlyCollection<PublicLessonCategoryDto>> LessonCategories(CancellationToken ct)
    {
        var categories = await db.LessonCategories.AsNoTracking()
            .Where(item => item.Status == PublicationStatus.Active)
            .OrderBy(item => item.SortOrder).ThenBy(item => item.Name)
            .Select(item => new PublicLessonCategoryDto(item.Id, item.Code, item.Name, item.Description, item.IconUrl, item.AudioUrl, item.SortOrder))
            .ToArrayAsync(ct);
        return categories;
    }

    [HttpGet("lessons")]
    public async Task<IReadOnlyCollection<PublicLessonDto>> Lessons([FromQuery] Guid? categoryId, CancellationToken ct)
    {
        var query = from lesson in db.Lessons.AsNoTracking()
                    join category in db.LessonCategories.AsNoTracking() on lesson.CategoryId equals category.Id
                    where lesson.Status == PublicationStatus.Active && category.Status == PublicationStatus.Active
                    select new { lesson, category };
        if (categoryId is Guid selectedCategoryId) query = query.Where(item => item.lesson.CategoryId == selectedCategoryId);
        return await query.OrderBy(item => item.category.SortOrder).ThenBy(item => item.lesson.Code)
            .Select(item => new PublicLessonDto(item.lesson.Id, item.lesson.CategoryId, item.category.Name, item.lesson.Code, item.lesson.Name, item.lesson.Description, item.lesson.Fen, item.lesson.MaximumMoves))
            .ToArrayAsync(ct);
    }

    private Guid? Actor() => Guid.TryParse(User.FindFirstValue(JwtRegisteredClaimNames.Sub), out var actor) ? actor : null;
}

public sealed record PublicLessonCategoryDto(Guid Id, string Code, string Name, string Description, string? IconUrl, string? AudioUrl, int SortOrder);
public sealed record PublicLessonDto(Guid Id, Guid CategoryId, string CategoryName, string Code, string Name, string Description, string Fen, int MaximumMoves);

