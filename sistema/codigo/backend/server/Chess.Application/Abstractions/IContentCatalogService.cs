using Chess.Contracts.V1;
namespace Chess.Application.Abstractions;
public interface IContentCatalogService { Task<IReadOnlyCollection<ContentCatalogItemDto>> ListAsync(string? kind, CancellationToken cancellationToken); Task<ContentCatalogItemDto> CreateAsync(SaveContentCatalogItemRequest request, CancellationToken cancellationToken); Task<ContentCatalogItemDto> UpdateAsync(Guid id, SaveContentCatalogItemRequest request, CancellationToken cancellationToken); }
