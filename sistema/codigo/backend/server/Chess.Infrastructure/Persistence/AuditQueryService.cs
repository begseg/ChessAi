using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class AuditQueryService(ChessDbContext db) : IAuditQueryService
{
    public async Task<IReadOnlyCollection<AuditEventDto>> ListAsync(int take, CancellationToken ct) => await (from audit in db.AuditEvents.AsNoTracking()
                                                                                                               join actor in db.Users.AsNoTracking() on audit.ActorUserId equals actor.Id
                                                                                                               orderby audit.OccurredAtUtc descending
                                                                                                               select new AuditEventDto(audit.Id, audit.ActorUserId, actor.DisplayName, audit.Method, audit.Route, audit.StatusCode, audit.StatusCode == 403 || audit.StatusCode == 404 ? "Denied" : "Allowed", audit.CorrelationId, audit.OccurredAtUtc)).Take(Math.Clamp(take, 1, 200)).ToListAsync(ct);
    public async Task<AuditEventPageDto> SearchAsync(string? search, string? method, int? statusCode, string? decision, int page, int pageSize, CancellationToken ct)
    {
        var query = from audit in db.AuditEvents.AsNoTracking() join actor in db.Users.AsNoTracking() on audit.ActorUserId equals actor.Id select new { audit, actor.DisplayName };
        var term = search?.Trim(); if (!string.IsNullOrWhiteSpace(term)) query = query.Where(x => x.DisplayName.Contains(term) || x.audit.Route.Contains(term) || x.audit.CorrelationId.Contains(term));
        if (!string.IsNullOrWhiteSpace(method)) query = query.Where(x => x.audit.Method == method.Trim());
        if (statusCode is >= 100 and <= 599) query = query.Where(x => x.audit.StatusCode == statusCode);
        if (string.Equals(decision?.Trim(), "Denied", StringComparison.OrdinalIgnoreCase)) query = query.Where(x => x.audit.StatusCode == 403 || x.audit.StatusCode == 404);
        if (string.Equals(decision?.Trim(), "Allowed", StringComparison.OrdinalIgnoreCase)) query = query.Where(x => x.audit.StatusCode != 403 && x.audit.StatusCode != 404);
        var size = Math.Clamp(pageSize, 5, 100); var count = await query.CountAsync(ct); var totalPages = count == 0 ? 0 : (int)Math.Ceiling(count / (double)size); var current = totalPages == 0 ? 1 : Math.Clamp(page, 1, totalPages);
        var items = await query.OrderByDescending(x => x.audit.OccurredAtUtc).ThenByDescending(x => x.audit.Id).Skip((current - 1) * size).Take(size).Select(x => new AuditEventDto(x.audit.Id, x.audit.ActorUserId, x.DisplayName, x.audit.Method, x.audit.Route, x.audit.StatusCode, x.audit.StatusCode == 403 || x.audit.StatusCode == 404 ? "Denied" : "Allowed", x.audit.CorrelationId, x.audit.OccurredAtUtc)).ToArrayAsync(ct);
        return new AuditEventPageDto(items, current, size, count, totalPages);
    }
}
