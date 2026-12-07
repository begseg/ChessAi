using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Integrations;

public sealed class TransactionalEmailOptions
{
    public const string SectionName = "TransactionalEmail";

    public bool Enabled { get; init; }
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 25;
    public bool EnableSsl { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string Password { get; init; } = string.Empty;
    public string FromAddress { get; init; } = string.Empty;
    public string FromDisplayName { get; init; } = "ChessFace";
    public string PublicWebBaseUrl { get; init; } = "http://localhost:5173";
}

public sealed class TransactionalEmailOptionsValidator : IValidateOptions<TransactionalEmailOptions>
{
    public ValidateOptionsResult Validate(string? name, TransactionalEmailOptions options)
    {
        if (!options.Enabled) return ValidateOptionsResult.Success;
        if (string.IsNullOrWhiteSpace(options.Host) || options.Host.Length > 253 || options.Host != options.Host.Trim())
            return ValidateOptionsResult.Fail("TransactionalEmail:Host is required when email delivery is enabled.");
        if (options.Port is < 1 or > 65535)
            return ValidateOptionsResult.Fail("TransactionalEmail:Port must be between 1 and 65535.");
        if (!System.Net.Mail.MailAddress.TryCreate(options.FromAddress, out _))
            return ValidateOptionsResult.Fail("TransactionalEmail:FromAddress must be a valid email address.");
        if (string.IsNullOrWhiteSpace(options.UserName) || string.IsNullOrWhiteSpace(options.Password))
            return ValidateOptionsResult.Fail("TransactionalEmail credentials are required when email delivery is enabled.");
        if (!Uri.TryCreate(options.PublicWebBaseUrl, UriKind.Absolute, out var baseUrl)
            || (baseUrl.Scheme != Uri.UriSchemeHttp && baseUrl.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(baseUrl.Query)
            || !string.IsNullOrEmpty(baseUrl.Fragment))
            return ValidateOptionsResult.Fail("TransactionalEmail:PublicWebBaseUrl must be an absolute HTTP(S) URL without query or fragment.");
        return ValidateOptionsResult.Success;
    }
}
