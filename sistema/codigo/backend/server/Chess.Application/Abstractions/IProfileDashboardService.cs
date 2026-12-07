using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IProfileDashboardService
{
    Task<ProfileDashboardDto> GetOwnDashboardAsync(Guid userId, CancellationToken cancellationToken);
}
