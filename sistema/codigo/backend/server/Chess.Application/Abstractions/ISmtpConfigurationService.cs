using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface ISmtpConfigurationService
{
    Task<SmtpConfigurationDto> GetAsync(CancellationToken cancellationToken);
    Task<SmtpConfigurationDto> SaveAsync(Guid actorUserId, SaveSmtpConfigurationRequest request, CancellationToken cancellationToken);
    Task SendTestAsync(Guid actorUserId, string recipientEmail, CancellationToken cancellationToken);
}
