using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

/// <summary>Server-side boundary for Mercado Pago. Browser clients never receive the access token.</summary>
public interface IMercadoPagoGateway
{
    Task<ProviderCheckoutDto> CreateCheckoutAsync(Guid enrollmentId, Guid studentUserId, CancellationToken ct);
    Task ProcessNotificationAsync(string? topic, string? type, string? dataId, string? signature, string? requestId, CancellationToken ct);
}
