namespace Chess.Api.Infrastructure;

internal sealed class LocalTestAccountsOptions
{
    public const string SectionName = "LocalTestAccounts";

    // Stored only in Development user-secrets, never in appsettings or source control.
    public string Password { get; init; } = string.Empty;
    // Explicit opt-in: local QA accounts must not silently reappear after a reset.
    public bool Enabled { get; init; }
}
