using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

/// <summary>Reads local recovery-drill prerequisites without creating backups or altering a database.</summary>
public interface IRecoveryReadinessService
{
    Task<AdminRecoveryReadinessDto> GetAsync(CancellationToken cancellationToken);
}
