using Chess.Application.Abstractions;
using Chess.Application.Authorization;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Games;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class AdminQueryService(ChessDbContext dbContext, IClock clock) : IAdminQueryService
{
    public async Task<AdminSummaryDto> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var totalUsers = await dbContext.Users.CountAsync(cancellationToken);
        var activeUsers = await dbContext.Users.CountAsync(item => item.IsActive, cancellationToken);
        var activeGames = await dbContext.Games.CountAsync(item => item.Status == GameStatus.Active, cancellationToken);
        var openChallenges = await dbContext.GameChallenges.CountAsync(item => item.Status == GameChallengeStatus.Pending && item.ExpiresAtUtc > clock.UtcNow, cancellationToken);
        return new AdminSummaryDto(activeUsers, totalUsers, activeGames, openChallenges);
    }

    public async Task<AdminUserPageDto> GetUsersAsync(string? search, string? role, bool? active, int page, int pageSize, string? sort, CancellationToken cancellationToken)
    {
        var resolvedPage = Math.Max(page, 1);
        var resolvedPageSize = Math.Clamp(pageSize, 5, 100);
        var query = FilterUsers(search, role, active);
        var totalCount = await query.CountAsync(cancellationToken);
        var users = await OrderUsers(query, sort).Skip((resolvedPage - 1) * resolvedPageSize).Take(resolvedPageSize).ToListAsync(cancellationToken);
        return new AdminUserPageDto(users.Select(Map).ToArray(), resolvedPage, resolvedPageSize, totalCount, totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)resolvedPageSize));
    }

    public async Task<IReadOnlyCollection<AdminUserDto>> ExportUsersAsync(string? search, string? role, bool? active, CancellationToken cancellationToken) =>
        (await OrderUsers(FilterUsers(search, role, active), "name_asc").Take(1000).ToListAsync(cancellationToken)).Select(Map).ToArray();

    public async Task<IReadOnlyCollection<AdminRoleDto>> GetRolesAsync(CancellationToken cancellationToken)
    {
        var counts = (await dbContext.UserRoles.AsNoTracking().Select(item => item.Role).ToListAsync(cancellationToken))
            .GroupBy(SystemRoleCompatibility.Normalize)
            .ToDictionary(group => group.Key, group => group.Count());

        return SecurityRoleCatalog.All
            .Select(definition => new AdminRoleDto(definition.Role.ToString(), definition.Name, definition.Description, definition.IsBaseRole, counts.GetValueOrDefault(definition.Role)))
            .OrderBy(item => item.Name, StringComparer.Ordinal)
            .ToArray();
    }

    public async Task<AdminRoleDetailDto> GetRoleAsync(string role, CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<SystemRole>(role, true, out var parsedRole) || !Enum.IsDefined(parsedRole) || SystemRoleCompatibility.IsRetired(parsedRole) || parsedRole == SystemRole.Player)
            throw new DomainException("identity.role_not_found", "Role was not found.");

        parsedRole = SystemRoleCompatibility.Normalize(parsedRole);
        var definition = SecurityRoleCatalog.Get(parsedRole);
        var members = await dbContext.Users.AsNoTracking().Include(item => item.Roles)
            .Where(item => item.Roles.Any(assignment => assignment.Role == parsedRole || (parsedRole == SystemRole.Architect && assignment.Role == SystemRole.DeveloperAdministrator)))
            .OrderBy(item => item.DisplayName).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        var accesses = Enum.GetValues<BackofficeResource>()
            .Select(resource => new { Resource = resource, Actions = BackofficePermissionMatrix.AllowedActions([parsedRole], resource) })
            .Where(item => item.Actions.Count > 0)
            .Select(item => $"{item.Resource}: {string.Join(", ", item.Actions)}")
            .ToArray();
        return new AdminRoleDetailDto(definition.Role.ToString(), definition.Name, definition.Description, definition.IsBaseRole, members.Select(Map).ToArray(), accesses);
    }

    private IQueryable<Chess.Domain.Identity.UserAccount> FilterUsers(string? search, string? role, bool? active)
    {
        var query = dbContext.Users.AsNoTracking().Include(item => item.Roles).AsQueryable();
        var normalizedSearch = search?.Trim();
        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            normalizedSearch = normalizedSearch[..Math.Min(normalizedSearch.Length, 80)];
            query = query.Where(item => item.DisplayName.Contains(normalizedSearch) || item.Email.Contains(normalizedSearch));
        }
        if (active.HasValue) query = query.Where(item => item.IsActive == active.Value);
        if (!string.IsNullOrWhiteSpace(role) && Enum.TryParse<Chess.Domain.Identity.SystemRole>(role, true, out var parsedRole) && !SystemRoleCompatibility.IsRetired(parsedRole)) { parsedRole = SystemRoleCompatibility.Normalize(parsedRole); query = query.Where(item => item.Roles.Any(item => item.Role == parsedRole || (parsedRole == SystemRole.Architect && item.Role == SystemRole.DeveloperAdministrator))); }
        else if (!string.IsNullOrWhiteSpace(role)) query = query.Where(_ => false);
        return query;
    }

    private static IQueryable<Chess.Domain.Identity.UserAccount> OrderUsers(IQueryable<Chess.Domain.Identity.UserAccount> query, string? sort) => sort switch
    {
        "name_asc" => query.OrderBy(item => item.DisplayName).ThenBy(item => item.Id),
        "name_desc" => query.OrderByDescending(item => item.DisplayName).ThenByDescending(item => item.Id),
        "created_asc" => query.OrderBy(item => item.CreatedAtUtc).ThenBy(item => item.Id),
        _ => query.OrderByDescending(item => item.CreatedAtUtc).ThenByDescending(item => item.Id)
    };

    private static AdminUserDto Map(Chess.Domain.Identity.UserAccount item) => new(
            item.Id,
            item.Email,
            item.DisplayName,
            item.IsActive,
            item.Roles.Select(role => SystemRoleCompatibility.CanonicalName(role.Role)).Distinct(StringComparer.Ordinal).OrderBy(role => role, StringComparer.Ordinal).ToArray(),
            item.CreatedAtUtc,
            item.UserName,
            item.PublicAvatarUrl,
            item.IsEmailConfirmed,
            item.LastLoginAtUtc);
}
