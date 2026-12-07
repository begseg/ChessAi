using Chess.Application.Abstractions;
using Chess.Application.Authorization;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class AcademyScopeAccessService(ChessDbContext db) : IAcademyScopeAccessService
{
    public Task<bool> IsAdministratorAsync(Guid actorUserId, CancellationToken ct) =>
        db.UserRoles.AsNoTracking().AnyAsync(item => item.UserId == actorUserId
            && (item.Role == SystemRole.Administrator || item.Role == SystemRole.Architect || item.Role == SystemRole.DeveloperAdministrator), ct);

    public async Task<bool> CanManageAcademyAsync(Guid academyId, Guid actorUserId, CancellationToken ct)
    {
        return await CanPerformAcademyActionAsync(academyId, actorUserId, BackofficeResource.Academy, BackofficeAction.Edit, ct);
    }

    public async Task EnsureCanManageAcademyAsync(Guid academyId, Guid actorUserId, CancellationToken ct)
    {
        await EnsureCanPerformAcademyActionAsync(academyId, actorUserId, BackofficeResource.Academy, BackofficeAction.Edit, ct);
    }

    public async Task<bool> CanPerformAcademyActionAsync(Guid academyId, Guid actorUserId, BackofficeResource resource, BackofficeAction action, CancellationToken ct)
    {
        var academy = await db.Academies.AsNoTracking().SingleOrDefaultAsync(item => item.Id == academyId, ct);
        if (academy is null) return false;

        // Academy ownership is the durable resource assignment. Do not require
        // a duplicate UserRole row here: authenticated Backoffice entry already
        // establishes the role claim, while the resource itself establishes its scope.
        var isAdministrator = await IsAdministratorAsync(actorUserId, ct);
        var effectiveRoles = isAdministrator
            ? new[] { SystemRole.Administrator }
            : academy.OwnerUserId == actorUserId ? new[] { SystemRole.AcademyOwner } : Array.Empty<SystemRole>();

        return BackofficePermissionMatrix.Allows(effectiveRoles, resource, action);
    }

    public async Task EnsureCanPerformAcademyActionAsync(Guid academyId, Guid actorUserId, BackofficeResource resource, BackofficeAction action, CancellationToken ct)
    {
        if (!await CanPerformAcademyActionAsync(academyId, actorUserId, resource, action, ct))
            throw new DomainException("academy.not_found", "Academy was not found.");
    }
}
