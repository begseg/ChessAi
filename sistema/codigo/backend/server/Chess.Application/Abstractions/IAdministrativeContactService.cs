using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;
public interface IAdministrativeContactService
{
    Task<IReadOnlyCollection<AdministrativeContactDto>> ListAsync(CancellationToken ct);
    Task<AdministrativeContactDto> GetAsync(Guid id, CancellationToken ct);
    Task<AdministrativeContactDto> CreateAsync(SaveAdministrativeContactRequest request, CancellationToken ct);
    Task<AdministrativeContactDto> UpdateAsync(Guid id, SaveAdministrativeContactRequest request, CancellationToken ct);
}
