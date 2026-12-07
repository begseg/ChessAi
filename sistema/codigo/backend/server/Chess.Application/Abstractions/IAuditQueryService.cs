using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IAuditQueryService
{
    Task<IReadOnlyCollection<AuditEventDto>> ListAsync(int take, CancellationToken ct);
    Task<AuditEventPageDto> SearchAsync(string? search, string? method, int? statusCode, string? decision, int page, int pageSize, CancellationToken ct);
}
