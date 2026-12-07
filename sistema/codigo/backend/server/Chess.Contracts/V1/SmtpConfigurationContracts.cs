namespace Chess.Contracts.V1;

public sealed record SmtpConfigurationDto(bool Enabled, string Host, int Port, bool EnableSsl, string UserName, bool HasPassword, string FromAddress, string FromDisplayName, DateTimeOffset? UpdatedAtUtc);
public sealed record SaveSmtpConfigurationRequest(bool Enabled, string Host, int Port, bool EnableSsl, string UserName, string? Password, string FromAddress, string FromDisplayName);
public sealed record SendSmtpTestRequest(string RecipientEmail);
