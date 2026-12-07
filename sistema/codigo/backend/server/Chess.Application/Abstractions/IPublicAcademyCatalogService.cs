using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IPublicAcademyCatalogService
{
    Task<IReadOnlyCollection<PublicAcademyDto>> ListActiveAcademiesAsync(string? search, Guid? actorUserId, CancellationToken ct);
    Task<PublicAcademyDirectoryPageDto> SearchActiveAcademiesAsync(string? search, string? course, bool onlyWithSeats, string? sort, int page, int pageSize, Guid? actorUserId, CancellationToken ct);
    Task<PublicAcademyDetailDto?> GetActiveAcademyAsync(Guid academyId, CancellationToken ct);
    Task<IReadOnlyCollection<PublicAcademyOfferingDto>> ListOpenOfferingsAsync(string? search, CancellationToken ct);
    Task<PublicAcademyOfferingDto?> GetOpenOfferingAsync(Guid offeringId, CancellationToken ct);
}
