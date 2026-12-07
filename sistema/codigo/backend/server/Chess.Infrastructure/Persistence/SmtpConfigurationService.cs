using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Administration;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;

namespace Chess.Infrastructure.Persistence;

internal sealed class SmtpConfigurationService(ChessDbContext db, IFieldProtector protector, IClock clock, ITransactionalEmailSender sender) : ISmtpConfigurationService
{
    public async Task<SmtpConfigurationDto> GetAsync(CancellationToken ct) => Map(await db.SmtpConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct));
    public async Task<SmtpConfigurationDto> SaveAsync(Guid actorId, SaveSmtpConfigurationRequest request, CancellationToken ct)
    {
        var item = await db.SmtpConfigurations.SingleOrDefaultAsync(x => x.Id == 1, ct) ?? SmtpConfiguration.Create();
        if (db.Entry(item).State == EntityState.Detached) db.SmtpConfigurations.Add(item);
        item.Update(request.Enabled, request.Host, request.Port, request.EnableSsl, request.UserName, request.FromAddress, request.FromDisplayName, string.IsNullOrWhiteSpace(request.Password) ? null : protector.Protect(request.Password), actorId, clock.UtcNow);
        if (item.Enabled && string.IsNullOrWhiteSpace(item.ProtectedPassword)) throw new DomainException("smtp.password_required", "Se requiere una contraseña SMTP para habilitar el envío.");
        await db.SaveChangesAsync(ct); return Map(item);
    }
    public async Task SendTestAsync(Guid actorId, string recipient, CancellationToken ct)
    {
        if (!System.Net.Mail.MailAddress.TryCreate(recipient, out _)) throw new DomainException("smtp.invalid_recipient", "El correo de prueba no es válido.");
        var item = await db.SmtpConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Id == 1, ct) ?? throw new DomainException("smtp.not_configured", "Configura SMTP antes de enviar una prueba.");
        if (!item.Enabled || string.IsNullOrWhiteSpace(item.ProtectedPassword)) throw new DomainException("smtp.not_enabled", "SMTP no está habilitado.");
        try
        {
            await sender.SendTestAsync(recipient, ct);
        }
        catch (SmtpFailedRecipientException)
        {
            throw new DomainException("smtp.recipient_rejected", "El servidor SMTP rechazó el correo destinatario.");
        }
        catch (Exception exception) when (exception is SmtpException or InvalidOperationException)
        {
            throw new DomainException("smtp.connection_failed", "No se pudo conectar o autenticar con el servidor SMTP. Revisa host, puerto, SSL/TLS, usuario y contraseña.");
        }
    }
    private static SmtpConfigurationDto Map(SmtpConfiguration? item) => item is null ? new(false, "", 25, false, "", false, "", "ChessFace", null) : new(item.Enabled, item.Host, item.Port, item.EnableSsl, item.UserName, !string.IsNullOrWhiteSpace(item.ProtectedPassword), item.FromAddress, item.FromDisplayName, item.UpdatedAtUtc);
}
