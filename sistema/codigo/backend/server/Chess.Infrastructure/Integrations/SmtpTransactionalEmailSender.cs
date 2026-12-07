using System.Net;
using System.Net.Mail;
using Chess.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Integrations;

internal sealed class SmtpTransactionalEmailSender(
    IOptions<TransactionalEmailOptions> options,
    Chess.Infrastructure.Persistence.ChessDbContext db,
    IFieldProtector protector,
    ILogger<SmtpTransactionalEmailSender> logger) : ITransactionalEmailSender
{
    private readonly TransactionalEmailOptions _options = options.Value;
    private static readonly Action<ILogger, Exception?> LogPasswordResetDeliveryFailure =
        LoggerMessage.Define(LogLevel.Error, new EventId(4101, "PasswordResetEmailDeliveryFailed"), "Password-reset email delivery failed.");

    public async Task SendPasswordResetAsync(string recipientEmail, string rawResetToken, CancellationToken cancellationToken)
    {
        var configuration = await ResolveDeliveryConfigurationAsync(cancellationToken);
        if (configuration is null) return;

        var resetLink = BuildResetLink(rawResetToken);
        using var message = new MailMessage
        {
            From = new MailAddress(configuration.FromAddress, configuration.FromDisplayName),
            Subject = "Restablece tu contraseña de ChessFace",
            Body = $"<p>Recibimos una solicitud para restablecer tu contraseña.</p><p><a href=\"{WebUtility.HtmlEncode(resetLink)}\">Restablecer contraseña</a></p><p>El enlace expira en 30 minutos. Si no solicitaste este cambio, puedes ignorar este correo.</p>",
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(recipientEmail));
        using var client = CreateClient(configuration);
        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (Exception exception) when (exception is SmtpException or InvalidOperationException)
        {
            LogPasswordResetDeliveryFailure(logger, exception);
            throw;
        }
    }

    public async Task SendEmailVerificationAsync(string recipientEmail, string rawVerificationToken, CancellationToken cancellationToken)
    {
        var configuration = await ResolveDeliveryConfigurationAsync(cancellationToken);
        if (configuration is null) return;

        var verificationLink = _options.PublicWebBaseUrl.TrimEnd('/') + "/confirmar-correo?token=" + Uri.EscapeDataString(rawVerificationToken);
        using var message = new MailMessage
        {
            From = new MailAddress(configuration.FromAddress, configuration.FromDisplayName),
            Subject = "Confirma tu correo de ChessFace",
            Body = $"<p>Confirma tu correo para activar todas las funciones de ChessFace.</p><p><a href=\"{WebUtility.HtmlEncode(verificationLink)}\">Confirmar correo</a></p><p>El enlace expira en 30 minutos.</p>",
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(recipientEmail));
        using var client = CreateClient(configuration);
        await client.SendMailAsync(message, cancellationToken);
    }

    public async Task SendTestAsync(string recipientEmail, CancellationToken cancellationToken)
    {
        var configured = await db.SmtpConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, cancellationToken);
        if (configured is null || !configured.Enabled || string.IsNullOrWhiteSpace(configured.ProtectedPassword))
            throw new InvalidOperationException("SMTP is not configured.");

        var configuration = new DeliveryConfiguration(configured.Host, configured.Port, configured.EnableSsl, configured.UserName, protector.Unprotect(configured.ProtectedPassword), configured.FromAddress, configured.FromDisplayName);
        using var message = new MailMessage
        {
            From = new MailAddress(configuration.FromAddress, configuration.FromDisplayName),
            Subject = "Prueba SMTP ChessFace",
            Body = "<p>La configuración SMTP local funciona correctamente.</p>",
            IsBodyHtml = true
        };
        message.To.Add(new MailAddress(recipientEmail));
        using var client = CreateClient(configuration);
        await client.SendMailAsync(message, cancellationToken);
    }

    private async Task<DeliveryConfiguration?> ResolveDeliveryConfigurationAsync(CancellationToken cancellationToken)
    {
        var local = await db.SmtpConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, cancellationToken);
        if (local?.Enabled == true && !string.IsNullOrWhiteSpace(local.ProtectedPassword))
            return new DeliveryConfiguration(local.Host, local.Port, local.EnableSsl, local.UserName, protector.Unprotect(local.ProtectedPassword), local.FromAddress, local.FromDisplayName);

        if (!_options.Enabled) return null;
        return new DeliveryConfiguration(_options.Host, _options.Port, _options.EnableSsl, _options.UserName, _options.Password, _options.FromAddress, _options.FromDisplayName);
    }

    private static SmtpClient CreateClient(DeliveryConfiguration configuration) => new(configuration.Host, configuration.Port)
    {
        EnableSsl = configuration.EnableSsl,
        UseDefaultCredentials = false,
        Credentials = new NetworkCredential(configuration.UserName, configuration.Password),
        DeliveryMethod = SmtpDeliveryMethod.Network
    };

    private string BuildResetLink(string rawResetToken) => $"{_options.PublicWebBaseUrl.TrimEnd('/')}/restablecer-contrasena?token={Uri.EscapeDataString(rawResetToken)}";

    private sealed record DeliveryConfiguration(string Host, int Port, bool EnableSsl, string UserName, string Password, string FromAddress, string FromDisplayName);
}
