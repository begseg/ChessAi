using Chess.Contracts.V1;
namespace Chess.Application.Abstractions;
public interface IUserAdministrationService { Task<AdminUserDto> UpdateRolesAsync(Guid targetUserId, UpdateUserRolesRequest request, Guid actorUserId, CancellationToken ct); Task<AdminUserDto> UpdateRoleMembershipAsync(Guid targetUserId, string role, bool isMember, Guid actorUserId, CancellationToken ct); Task<AdminUserDto> UpdateStatusAsync(Guid targetUserId, UpdateUserStatusRequest request, Guid actorUserId, CancellationToken ct); }
