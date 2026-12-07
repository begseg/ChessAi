using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

/// <summary>Read-only catalog used by authenticated players to choose a practice bot.</summary>
public interface IBotCatalogService
{
    Task<IReadOnlyCollection<ActiveBotDto>> ListActiveAsync(CancellationToken cancellationToken);
    Task<ActiveBotDto> GetActiveAsync(Guid botId, CancellationToken cancellationToken);
}
