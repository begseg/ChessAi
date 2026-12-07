using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;
namespace Chess.Infrastructure.Persistence;
internal sealed class UserAdministrationService(ChessDbContext db, IClock clock, IClassroomConnectionRevoker classroomConnections, INotificationConnectionRevoker notificationConnections, IGameConnectionRevoker gameConnections, IBattleRushConnectionRevoker battleRushConnections) : IUserAdministrationService
{
 public async Task<AdminUserDto> UpdateRolesAsync(Guid targetUserId, UpdateUserRolesRequest request, Guid actorUserId, CancellationToken ct)
 {
  if (targetUserId == actorUserId) throw new DomainException("identity.self_role_change_forbidden", "You cannot change your own roles.");
  var user=await db.Users.SingleOrDefaultAsync(x=>x.Id==targetUserId,ct)??throw new DomainException("identity.user_not_found","User was not found.");
  var roles=(request.Roles??[]).Select(ParseAssignableRole).Append(SystemRole.Player).Append(SystemRole.General).Distinct().ToHashSet();
  var existing=await db.UserRoles.Where(x=>x.UserId==targetUserId).ToListAsync(ct);
  if(user.IsActive && existing.Any(item=>item.Role==SystemRole.Administrator) && !roles.Contains(SystemRole.Administrator)) await EnsureAnotherActiveAdministratorAsync(targetUserId,ct);
  db.UserRoles.RemoveRange(existing.Where(item=>SystemRoleCompatibility.IsRetired(item.Role)||!roles.Contains(SystemRoleCompatibility.Normalize(item.Role))));
  var assignedCanonical=existing.Where(item=>!SystemRoleCompatibility.IsRetired(item.Role)).Select(item=>SystemRoleCompatibility.Normalize(item.Role)).ToHashSet();
  foreach(var role in roles.Except(assignedCanonical)) db.UserRoles.Add(UserRoleAssignment.Create(user.Id,role,clock.UtcNow));
  user.InvalidateSessions(clock.UtcNow);
  foreach(var session in await db.RefreshSessions.Where(x=>x.UserId==targetUserId&&x.RevokedAtUtc==null).ToListAsync(ct)) session.Revoke(clock.UtcNow);
  await db.SaveChangesAsync(ct);
  await RevokePrivateRealtimeAccessAsync(targetUserId,ct);
  return Map(user,roles.Select(SystemRoleCompatibility.CanonicalName));
 }
 public async Task<AdminUserDto> UpdateRoleMembershipAsync(Guid targetUserId, string role, bool isMember, Guid actorUserId, CancellationToken ct)
 {
  var parsedRole=ParseAssignableRole(role);
  if(!isMember && parsedRole is SystemRole.Player or SystemRole.General) throw new DomainException("identity.base_role_required","Base roles cannot be removed.");
  var assigned = await db.UserRoles.AsNoTracking().Where(item=>item.UserId==targetUserId).Select(item=>item.Role).ToListAsync(ct);
  if(isMember) assigned.Add(parsedRole); else assigned.RemoveAll(item=>item==parsedRole);
  return await UpdateRolesAsync(targetUserId,new UpdateUserRolesRequest(assigned.Select(item=>item.ToString()).ToArray()),actorUserId,ct);
 }
 public async Task<AdminUserDto> UpdateStatusAsync(Guid targetUserId, UpdateUserStatusRequest request, Guid actorUserId, CancellationToken ct) { if (targetUserId == actorUserId) throw new DomainException("identity.self_status_change_forbidden", "You cannot change your own account status."); var user=await db.Users.Include(x=>x.Roles).SingleOrDefaultAsync(x=>x.Id==targetUserId,ct)??throw new DomainException("identity.user_not_found","User was not found."); if(!request.IsActive && user.IsActive && user.Roles.Any(item=>item.Role==SystemRole.Administrator)) await EnsureAnotherActiveAdministratorAsync(targetUserId,ct); if(request.IsActive) user.SetActive(true,clock.UtcNow); else user.Deactivate(request.Reason ?? string.Empty, request.ReactivateAtUtc, clock.UtcNow); if(!request.IsActive) foreach(var session in await db.RefreshSessions.Where(x=>x.UserId==targetUserId && x.RevokedAtUtc==null).ToListAsync(ct)) session.Revoke(clock.UtcNow); var notification = Chess.Domain.Academy.UserNotification.Create(user.Id, request.IsActive ? "identity.account_activated" : "identity.account_deactivated", request.IsActive ? "Cuenta activada" : "Cuenta desactivada", request.IsActive ? "Un administrador activó tu cuenta." : "Un administrador suspendió temporalmente tu cuenta.", null, clock.UtcNow); db.UserNotifications.Add(notification); db.NotificationOutboxMessages.Add(Chess.Domain.Academy.NotificationOutboxMessage.Create(notification, clock.UtcNow)); await db.SaveChangesAsync(ct); if(!request.IsActive) await RevokePrivateRealtimeAccessAsync(targetUserId,ct); return Map(user,user.Roles.Select(x=>SystemRoleCompatibility.CanonicalName(x.Role))); }
 private static AdminUserDto Map(UserAccount user,IEnumerable<string> roles) => new(user.Id,user.Email,user.DisplayName,user.IsActive,roles.Distinct(StringComparer.Ordinal).OrderBy(x=>x).ToArray(),user.CreatedAtUtc,user.UserName,user.PublicAvatarUrl,user.IsEmailConfirmed,user.LastLoginAtUtc);
 private async Task EnsureAnotherActiveAdministratorAsync(Guid excludedUserId,CancellationToken ct) { if(!await db.Users.AnyAsync(item=>item.Id!=excludedUserId&&item.IsActive&&item.Roles.Any(role=>role.Role==SystemRole.Administrator),ct)) throw new DomainException("identity.last_administrator_required","At least one active administrator must remain."); }
 private static SystemRole ParseAssignableRole(string value)
 {
  if(!Enum.TryParse<SystemRole>(value,true,out var parsedRole)||!Enum.IsDefined(parsedRole)||SystemRoleCompatibility.IsRetired(parsedRole)) throw new DomainException("identity.invalid_role","A requested role is invalid.");
  return parsedRole;
 }
 private Task RevokePrivateRealtimeAccessAsync(Guid userId, CancellationToken ct) => Task.WhenAll(classroomConnections.RevokeUserClassroomAccessAsync(userId,ct), notificationConnections.RevokeUserNotificationAccessAsync(userId,ct), gameConnections.RevokeUserGameAccessAsync(userId,ct), battleRushConnections.RevokeUserBattleRushAccessAsync(userId,ct));
}
