using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IGameArbitrationService
{
    Task<AdminGamePageDto> SearchAsync(string? search, string? status, int page, int pageSize, CancellationToken cancellationToken);
    Task<AdminGameDetailDto> GetAsync(Guid gameId, CancellationToken cancellationToken);
    Task<AdminGameDetailDto> PauseAsync(Guid gameId, Guid administratorId, string reason, CancellationToken cancellationToken);
    Task<AdminGameDetailDto> ResumeAsync(Guid gameId, Guid administratorId, string reason, CancellationToken cancellationToken);
    Task<AdminGameDetailDto> ResolveAsync(Guid gameId, Guid administratorId, string result, string reason, CancellationToken cancellationToken);
    Task<AdminGameDetailDto> ForfeitAsync(Guid gameId, Guid administratorId, Guid losingPlayerId, string reason, CancellationToken cancellationToken);
    Task<AdminGameDetailDto> CancelAsync(Guid gameId, Guid administratorId, string reason, CancellationToken cancellationToken);
}
