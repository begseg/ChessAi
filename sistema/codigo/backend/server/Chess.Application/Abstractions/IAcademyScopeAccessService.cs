using Chess.Application.Authorization;

namespace Chess.Application.Abstractions;

/// <summary>Authoritative academy ownership boundary shared by administrative services.</summary>
public interface IAcademyScopeAccessService
{
    Task<bool> IsAdministratorAsync(Guid actorUserId, CancellationToken ct);
    Task<bool> CanManageAcademyAsync(Guid academyId, Guid actorUserId, CancellationToken ct);
    Task EnsureCanManageAcademyAsync(Guid academyId, Guid actorUserId, CancellationToken ct);
    Task<bool> CanPerformAcademyActionAsync(Guid academyId, Guid actorUserId, BackofficeResource resource, BackofficeAction action, CancellationToken ct);
    Task EnsureCanPerformAcademyActionAsync(Guid academyId, Guid actorUserId, BackofficeResource resource, BackofficeAction action, CancellationToken ct);
}
