using Chess.Contracts.V1;
namespace Chess.Application.Abstractions;
public interface IAuditQueryService { Task<IReadOnlyCollection<AuditEventDto>> ListAsync(int take, CancellationToken ct); }
