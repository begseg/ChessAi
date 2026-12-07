using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Integrations;

public sealed class JitsiOptions
{
    public const string SectionName = "Jitsi";
    public string Domain { get; init; } = "jitsi2.lexonlms.com";
}

public sealed class JitsiOptionsValidator : IValidateOptions<JitsiOptions>
{
    public ValidateOptionsResult Validate(string? name, JitsiOptions options) =>
        IsValidDomain(options.Domain)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("Jitsi:Domain must be a hostname without scheme, path, query, port or whitespace.");

    public static bool IsValidDomain(string? domain)
    {
        if (string.IsNullOrWhiteSpace(domain) || domain.Length > 253 || domain != domain.Trim()) return false;
        if (!Uri.TryCreate($"https://{domain}", UriKind.Absolute, out var uri)) return false;
        return uri.Scheme == Uri.UriSchemeHttps
            && uri.Port == 443
            && uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase);
    }
}
