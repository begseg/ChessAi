namespace Chess.Domain.Administration;

/// <summary>Single local SMTP profile. The password is always Data Protection ciphertext.</summary>
public sealed class SmtpConfiguration
{
    private SmtpConfiguration() { }
    public int Id { get; private set; }
    public bool Enabled { get; private set; }
    public string Host { get; private set; } = string.Empty;
    public int Port { get; private set; } = 25;
    public bool EnableSsl { get; private set; }
    public string UserName { get; private set; } = string.Empty;
    public string ProtectedPassword { get; private set; } = string.Empty;
    public string FromAddress { get; private set; } = string.Empty;
    public string FromDisplayName { get; private set; } = "ChessFace";
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public Guid UpdatedByUserId { get; private set; }

    public static SmtpConfiguration Create() => new();
    public void Update(bool enabled, string host, int port, bool enableSsl, string userName, string fromAddress, string fromDisplayName, string? protectedPassword, Guid actorId, DateTimeOffset now)
    {
        if (actorId == Guid.Empty || port is < 1 or > 65535 || host.Trim().Length > 253 || userName.Trim().Length > 320 || fromDisplayName.Trim().Length > 160)
            throw new Common.DomainException("smtp.invalid", "La configuración SMTP no es válida.");
        if (enabled && (host.Trim().Length == 0 || !System.Net.Mail.MailAddress.TryCreate(fromAddress, out _)))
            throw new Common.DomainException("smtp.invalid", "Host y correo remitente son obligatorios cuando SMTP está habilitado.");
        Enabled = enabled; Host = host.Trim(); Port = port; EnableSsl = enableSsl; UserName = userName.Trim();
        FromAddress = fromAddress.Trim(); FromDisplayName = string.IsNullOrWhiteSpace(fromDisplayName) ? "ChessFace" : fromDisplayName.Trim();
        if (!string.IsNullOrWhiteSpace(protectedPassword)) ProtectedPassword = protectedPassword;
        UpdatedAtUtc = now; UpdatedByUserId = actorId;
    }
}
