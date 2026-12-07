using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IMercadoPagoConfigurationService
{
    Task<MercadoPagoConfigurationDto> GetAsync(CancellationToken cancellationToken);
    Task<MercadoPagoConfigurationDto> SaveAsync(Guid actorUserId, SaveMercadoPagoConfigurationRequest request, CancellationToken cancellationToken);
    Task<MercadoPagoConnectionTestDto> TestAsync(CancellationToken cancellationToken);
}
