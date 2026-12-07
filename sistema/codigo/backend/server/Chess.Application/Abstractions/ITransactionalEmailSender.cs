namespace Chess.Application.Abstractions;

/// <summary>
/// Delivers security-sensitive account messages. Implementations must never log
/// the destination address, token or action link.
/// </summary>
public interface ITransactionalEmailSender
{
    Task SendPasswordResetAsync(string recipientEmail, string rawResetToken, CancellationToken cancellationToken);
    Task SendTestAsync(string recipientEmail, CancellationToken cancellationToken);
    Task SendEmailVerificationAsync(string recipientEmail, string rawVerificationToken, CancellationToken cancellationToken);
}
