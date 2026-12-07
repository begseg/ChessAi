namespace Chess.Domain.Administration;

/// <summary>Single platform-owned Mercado Pago profile. Provider secrets are always stored as ciphertext.</summary>
public sealed class MercadoPagoConfiguration
{
    private MercadoPagoConfiguration() { }
    public int Id { get; private set; }
    public bool Enabled { get; private set; }
    public bool IsProduction { get; private set; }
    public string ProtectedAccessToken { get; private set; } = string.Empty;
    public string ProtectedWebhookSecret { get; private set; } = string.Empty;
    public string PublicWebBaseUrl { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public Guid UpdatedByUserId { get; private set; }

    public static MercadoPagoConfiguration Create() => new();

    public void Update(bool enabled, bool isProduction, string publicWebBaseUrl, string? protectedAccessToken, string? protectedWebhookSecret, Guid actorId, DateTimeOffset now)
    {
        if (actorId == Guid.Empty) throw new Common.DomainException("mercadopago.invalid", "La configuración de Mercado Pago no es válida.");
        var url = publicWebBaseUrl.Trim().TrimEnd('/');
        if (enabled && (!Uri.TryCreate(url, UriKind.Absolute, out var parsed) || parsed.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(parsed.UserInfo) || (parsed.AbsolutePath != "/" && !string.IsNullOrEmpty(parsed.AbsolutePath)) || !string.IsNullOrEmpty(parsed.Query) || !string.IsNullOrEmpty(parsed.Fragment)))
            throw new Common.DomainException("mercadopago.invalid_public_url", "La URL pública debe ser un origen HTTPS válido.");
        Enabled = enabled;
        IsProduction = isProduction;
        PublicWebBaseUrl = url;
        if (!string.IsNullOrWhiteSpace(protectedAccessToken)) ProtectedAccessToken = protectedAccessToken;
        if (!string.IsNullOrWhiteSpace(protectedWebhookSecret)) ProtectedWebhookSecret = protectedWebhookSecret;
        UpdatedAtUtc = now;
        UpdatedByUserId = actorId;
    }
}
