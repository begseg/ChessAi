namespace Chess.Infrastructure.Integrations;

internal sealed record MercadoPagoRuntimeSettings(bool Enabled, bool IsProduction, string AccessToken, string WebhookSecret, string PublicWebBaseUrl);
