using System.Net.Http.Headers;
using System.Text.Json;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Administration;
using Chess.Domain.Common;
using Chess.Infrastructure.Integrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Persistence;

internal sealed class MercadoPagoConfigurationService(ChessDbContext db, IFieldProtector protector, IClock clock, IHttpClientFactory clients, IOptions<MercadoPagoOptions> fallback) : IMercadoPagoConfigurationService
{
    public async Task<MercadoPagoConfigurationDto> GetAsync(CancellationToken ct) => Map(await db.MercadoPagoConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct), fallback.Value);

    public async Task<MercadoPagoConfigurationDto> SaveAsync(Guid actorId, SaveMercadoPagoConfigurationRequest request, CancellationToken ct)
    {
        var existing = await db.MercadoPagoConfigurations.SingleOrDefaultAsync(x => x.Id == 1, ct);
        var item = existing ?? MercadoPagoConfiguration.Create();
        if (db.Entry(item).State == EntityState.Detached) db.MercadoPagoConfigurations.Add(item);
        var protectedAccessToken = string.IsNullOrWhiteSpace(request.AccessToken)
            ? existing is null && !string.IsNullOrWhiteSpace(fallback.Value.AccessToken) ? protector.Protect(fallback.Value.AccessToken.Trim()) : null
            : protector.Protect(request.AccessToken.Trim());
        var protectedWebhookSecret = string.IsNullOrWhiteSpace(request.WebhookSecret)
            ? existing is null && !string.IsNullOrWhiteSpace(fallback.Value.WebhookSecret) ? protector.Protect(fallback.Value.WebhookSecret.Trim()) : null
            : protector.Protect(request.WebhookSecret.Trim());
        item.Update(request.Enabled, request.IsProduction, request.PublicWebBaseUrl,
            protectedAccessToken, protectedWebhookSecret, actorId, clock.UtcNow);
        if (item.Enabled && string.IsNullOrWhiteSpace(item.ProtectedAccessToken)) throw new DomainException("mercadopago.access_token_required", "Se requiere un Access Token para habilitar Mercado Pago.");
        if (item.Enabled && string.IsNullOrWhiteSpace(item.ProtectedWebhookSecret)) throw new DomainException("mercadopago.webhook_secret_required", "Se requiere la clave del webhook para habilitar Mercado Pago.");
        await db.SaveChangesAsync(ct);
        return Map(item, fallback.Value);
    }

    public async Task<MercadoPagoConnectionTestDto> TestAsync(CancellationToken ct)
    {
        var settings = await MercadoPagoRuntimeSettingsResolver.ResolveAsync(db, protector, fallback.Value, ct);
        if (!settings.Enabled || string.IsNullOrWhiteSpace(settings.AccessToken)) throw new DomainException("mercadopago.not_enabled", "Mercado Pago no está habilitado.");
        var client = clients.CreateClient(nameof(MercadoPagoGateway));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
        using var response = await client.GetAsync("https://api.mercadopago.com/users/me", ct);
        if (!response.IsSuccessStatusCode) throw new DomainException("mercadopago.connection_failed", "Mercado Pago rechazó las credenciales configuradas.");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var accountId = document.RootElement.TryGetProperty("id", out var id) ? id.ToString() : "Cuenta validada";
        return new(true, accountId, settings.IsProduction ? "Producción" : "Prueba");
    }

    private static MercadoPagoConfigurationDto Map(MercadoPagoConfiguration? item, MercadoPagoOptions fallback) => item is null
        ? new(fallback.Enabled, false, !string.IsNullOrWhiteSpace(fallback.AccessToken), !string.IsNullOrWhiteSpace(fallback.WebhookSecret), fallback.PublicWebBaseUrl, null)
        : new(item.Enabled, item.IsProduction, !string.IsNullOrWhiteSpace(item.ProtectedAccessToken), !string.IsNullOrWhiteSpace(item.ProtectedWebhookSecret), item.PublicWebBaseUrl, item.UpdatedAtUtc);
}

internal static class MercadoPagoRuntimeSettingsResolver
{
    public static async Task<MercadoPagoRuntimeSettings> ResolveAsync(ChessDbContext db, IFieldProtector protector, MercadoPagoOptions fallback, CancellationToken ct)
    {
        var item = await db.MercadoPagoConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct);
        if (item is null) return new(fallback.Enabled, false, fallback.AccessToken, fallback.WebhookSecret, fallback.PublicWebBaseUrl.TrimEnd('/'));
        return new(item.Enabled, item.IsProduction,
            protector.Unprotect(item.ProtectedAccessToken),
            protector.Unprotect(item.ProtectedWebhookSecret),
            item.PublicWebBaseUrl.TrimEnd('/'));
    }
}
