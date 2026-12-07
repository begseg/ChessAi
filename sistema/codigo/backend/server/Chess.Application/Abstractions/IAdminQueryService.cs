using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IAdminQueryService
{
    Task<AdminSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);

    Task<AdminUserPageDto> GetUsersAsync(string? search, string? role, bool? active, int page, int pageSize, string? sort, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AdminUserDto>> ExportUsersAsync(string? search, string? role, bool? active, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<AdminRoleDto>> GetRolesAsync(CancellationToken cancellationToken);
    Task<AdminRoleDetailDto> GetRoleAsync(string role, CancellationToken cancellationToken);
}
