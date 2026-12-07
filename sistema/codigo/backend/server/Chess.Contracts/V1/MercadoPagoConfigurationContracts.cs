namespace Chess.Contracts.V1;

public sealed record MercadoPagoConfigurationDto(bool Enabled, bool IsProduction, bool HasAccessToken, bool HasWebhookSecret, string PublicWebBaseUrl, DateTimeOffset? UpdatedAtUtc);
public sealed record SaveMercadoPagoConfigurationRequest(bool Enabled, bool IsProduction, string? AccessToken, string? WebhookSecret, string PublicWebBaseUrl);
public sealed record MercadoPagoConnectionTestDto(bool Connected, string AccountId, string Environment);
