using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Integrations;

public sealed class MercadoPagoOptions
{
    public const string SectionName = "MercadoPago";
    public bool Enabled { get; init; }
    public string AccessToken { get; init; } = string.Empty;
    public string WebhookSecret { get; init; } = string.Empty;
    public string PublicWebBaseUrl { get; init; } = string.Empty;
}

public sealed class MercadoPagoOptionsValidator : IValidateOptions<MercadoPagoOptions>
{
    public ValidateOptionsResult Validate(string? name, MercadoPagoOptions options)
    {
        if (!options.Enabled) return ValidateOptionsResult.Success;
        if (string.IsNullOrWhiteSpace(options.AccessToken)) return ValidateOptionsResult.Fail("MercadoPago:AccessToken is required when MercadoPago is enabled.");
        if (string.IsNullOrWhiteSpace(options.WebhookSecret)) return ValidateOptionsResult.Fail("MercadoPago:WebhookSecret is required when MercadoPago is enabled.");
        if (!Uri.TryCreate(options.PublicWebBaseUrl, UriKind.Absolute, out var baseUri) || baseUri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(baseUri.UserInfo) || !string.IsNullOrEmpty(baseUri.Query) || !string.IsNullOrEmpty(baseUri.Fragment)) return ValidateOptionsResult.Fail("MercadoPago:PublicWebBaseUrl must be an HTTPS origin.");
        return ValidateOptionsResult.Success;
    }
}
