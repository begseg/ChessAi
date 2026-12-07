using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
[Authorize(Policy = ChessAuthorizationPolicies.MigrationAdministration)]
[Route("api/v1/admin/migration/imports")]
public sealed class LegacyDataImportController(ILegacyDataImportService imports) : ControllerBase
{
    [HttpPost("countries")]
    public Task<LegacyCountryImportBatchDto> ImportCountries(ImportLegacyCountriesRequest request, CancellationToken ct) => imports.ImportCountriesAsync(request, Actor(), ct);

    [HttpPost("countries/preview")]
    public Task<LegacyImportPreviewDto> PreviewCountries(ImportLegacyCountriesRequest request, CancellationToken ct) => imports.PreviewCountriesAsync(request, Actor(), ct);

    [HttpGet("countries")]
    public Task<IReadOnlyCollection<LegacyCountryImportBatchDto>> ListCountryBatches(CancellationToken ct) => imports.ListCountryBatchesAsync(ct);

    [HttpGet("countries/{batchId:guid}/activation-preview")]
    public Task<LegacyImportActivationPreviewDto> PreviewCountryActivation(Guid batchId, [FromQuery] string action, CancellationToken ct) => imports.PreviewCountryBatchActivationAsync(batchId, action, ct);

    [HttpPost("countries/{batchId:guid}/revert")]
    public Task<LegacyCountryImportBatchDto> RevertCountries(Guid batchId, CancellationToken ct) => imports.RevertCountryBatchAsync(batchId, Actor(), ct);

    [HttpPost("countries/{batchId:guid}/restore")]
    public Task<LegacyCountryImportBatchDto> RestoreCountries(Guid batchId, CancellationToken ct) => imports.RestoreCountryBatchAsync(batchId, Actor(), ct);

    [HttpPost("academies")]
    public Task<LegacyAcademyImportBatchDto> ImportAcademies(ImportLegacyAcademiesRequest request, CancellationToken ct) => imports.ImportAcademiesAsync(request, Actor(), ct);

    [HttpPost("academies/preview")]
    public Task<LegacyImportPreviewDto> PreviewAcademies(ImportLegacyAcademiesRequest request, CancellationToken ct) => imports.PreviewAcademiesAsync(request, Actor(), ct);

    [HttpGet("academies")]
    public Task<IReadOnlyCollection<LegacyAcademyImportBatchDto>> ListAcademyBatches(CancellationToken ct) => imports.ListAcademyBatchesAsync(ct);

    [HttpGet("academies/{batchId:guid}/activation-preview")]
    public Task<LegacyImportActivationPreviewDto> PreviewAcademyActivation(Guid batchId, [FromQuery] string action, CancellationToken ct) => imports.PreviewAcademyBatchActivationAsync(batchId, action, ct);

    [HttpPost("academies/{batchId:guid}/revert")]
    public Task<LegacyAcademyImportBatchDto> RevertAcademies(Guid batchId, CancellationToken ct) => imports.RevertAcademyBatchAsync(batchId, Actor(), ct);

    [HttpPost("academies/{batchId:guid}/restore")]
    public Task<LegacyAcademyImportBatchDto> RestoreAcademies(Guid batchId, CancellationToken ct) => imports.RestoreAcademyBatchAsync(batchId, Actor(), ct);

    [HttpPost("courses")]
    public Task<LegacyCourseImportBatchDto> ImportCourses(ImportLegacyCoursesRequest request, CancellationToken ct) => imports.ImportCoursesAsync(request, Actor(), ct);

    [HttpPost("courses/preview")]
    public Task<LegacyImportPreviewDto> PreviewCourses(ImportLegacyCoursesRequest request, CancellationToken ct) => imports.PreviewCoursesAsync(request, Actor(), ct);

    [HttpGet("courses")]
    public Task<IReadOnlyCollection<LegacyCourseImportBatchDto>> ListCourseBatches(CancellationToken ct) => imports.ListCourseBatchesAsync(ct);

    [HttpGet("courses/{batchId:guid}/activation-preview")]
    public Task<LegacyImportActivationPreviewDto> PreviewCourseActivation(Guid batchId, [FromQuery] string action, CancellationToken ct) => imports.PreviewCourseBatchActivationAsync(batchId, action, ct);

    [HttpPost("courses/{batchId:guid}/revert")]
    public Task<LegacyCourseImportBatchDto> RevertCourses(Guid batchId, CancellationToken ct) => imports.RevertCourseBatchAsync(batchId, Actor(), ct);

    [HttpPost("courses/{batchId:guid}/restore")]
    public Task<LegacyCourseImportBatchDto> RestoreCourses(Guid batchId, CancellationToken ct) => imports.RestoreCourseBatchAsync(batchId, Actor(), ct);

    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException());
}
