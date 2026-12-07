using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

/// <summary>
/// Local administration of the legacy Pais catalog.  The legacy source remains
/// read-only; flags are stored only under this application's managed uploads.
/// </summary>
[ApiController]
[Authorize(Policy = ChessAuthorizationPolicies.SystemAdministration)]
[Route("api/v1/admin/countries")]
public sealed class AdminCountriesController(IAcademyAdministrationService service, IWebHostEnvironment environment) : ControllerBase
{
    private const long MaximumImageBytes = 5 * 1024 * 1024;

    [HttpGet]
    public Task<IReadOnlyCollection<AdminCountryDto>> List(CancellationToken ct) => service.ListAdminCountriesAsync(ct);

    [HttpGet("{countryId:guid}")]
    public Task<AdminCountryDto> Get(Guid countryId, CancellationToken ct) => service.GetAdminCountryAsync(countryId, ct);

    [HttpPost]
    public Task<AdminCountryDto> Create(SaveCountryRequest request, CancellationToken ct) => service.CreateCountryAsync(request, ct);

    [HttpPut("{countryId:guid}")]
    public Task<AdminCountryDto> Update(Guid countryId, SaveCountryRequest request, CancellationToken ct) => service.UpdateCountryAsync(countryId, request, ct);

    [HttpPost("{countryId:guid}/flag")]
    [RequestSizeLimit(MaximumImageBytes)]
    [EnableRateLimiting("media-image-upload")]
    public async Task<AdminCountryDto> UploadFlag(Guid countryId, [FromForm] CountryFlagUploadRequest request, CancellationToken ct)
    {
        // Resolve first: an upload cannot create a dangling folder for an unknown record.
        var current = await service.GetAdminCountryAsync(countryId, ct);
        var image = await AcademyImageUploadPolicy.ReadAsync(request.File, MaximumImageBytes, ct)
            ?? throw new BadHttpRequestException("An image file is required.");
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var directory = Path.Combine(root, "uploads", "countries", countryId.ToString("D"));
        Directory.CreateDirectory(directory);
        var relativePath = $"/uploads/countries/{countryId:D}/flag{image.Extension}";
        var destination = Path.Combine(directory, $"flag{image.Extension}");
        var temporaryPath = destination + ".uploading";
        await System.IO.File.WriteAllBytesAsync(temporaryPath, image.Content, ct);
        System.IO.File.Move(temporaryPath, destination, true);
        try
        {
            var updated = await service.UpdateCountryFlagAsync(countryId, relativePath, ct);
            if (!string.Equals(current.FlagImagePath, relativePath, StringComparison.Ordinal)) DeleteManagedFlag(current.FlagImagePath);
            return updated;
        }
        catch
        {
            DeleteManagedFlag(relativePath);
            throw;
        }
    }

    [HttpDelete("{countryId:guid}/flag")]
    public async Task<AdminCountryDto> DeleteFlag(Guid countryId, CancellationToken ct)
    {
        var country = await service.GetAdminCountryAsync(countryId, ct);
        var priorPath = country.FlagImagePath;
        var updated = await service.UpdateCountryFlagAsync(countryId, null, ct);
        DeleteManagedFlag(priorPath);
        return updated;
    }

    private void DeleteManagedFlag(string? path)
    {
        const string prefix = "/uploads/countries/";
        if (string.IsNullOrWhiteSpace(path) || !path.StartsWith(prefix, StringComparison.Ordinal) || path.IndexOfAny(['\\', '\r', '\n']) >= 0) return;
        var relative = path[prefix.Length..].Replace('/', Path.DirectorySeparatorChar);
        var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var candidate = Path.GetFullPath(Path.Combine(root, "uploads", "countries", relative));
        var managedRoot = Path.GetFullPath(Path.Combine(root, "uploads", "countries")) + Path.DirectorySeparatorChar;
        if (!candidate.StartsWith(managedRoot, StringComparison.OrdinalIgnoreCase)) throw new DomainException("country.invalid_flag_path", "Invalid managed country flag path.");
        if (System.IO.File.Exists(candidate)) System.IO.File.Delete(candidate);
    }
}

public sealed class CountryFlagUploadRequest { public IFormFile? File { get; init; } }
