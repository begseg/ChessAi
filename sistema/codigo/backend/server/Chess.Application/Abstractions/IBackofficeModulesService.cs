using Chess.Contracts.V1;
namespace Chess.Application.Abstractions;
public interface IBackofficeModulesService
{
    Task<IReadOnlyCollection<BackofficeModuleItemDto>> ListAsync(CancellationToken ct);
    Task<BackofficeModuleItemDto> CreateAsync(CreateBackofficeModuleItemRequest request, Guid actorId, CancellationToken ct);
    Task<BackofficeModuleItemDto> UpdateAsync(Guid id, UpdateBackofficeModuleItemRequest request, Guid actorId, CancellationToken ct);
    Task ArchiveAsync(Guid id, string moduleName, Guid actorId, CancellationToken ct);
    Task RestoreAsync(Guid id, string moduleName, Guid actorId, CancellationToken ct);
    Task PermanentlyDeleteAsync(Guid id, string moduleName, Guid actorId, CancellationToken ct);
}
