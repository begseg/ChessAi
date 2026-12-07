using System.Data;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class TournamentChatService(ChessDbContext db, IClock clock, ITournamentChatRealtimePublisher realtime) : ITournamentChatService
{
    private const int RetentionDays = 365;

    public async Task<TournamentChatPageDto> ListPublicAsync(Guid tournamentId, Guid? beforeMessageId, int limit, CancellationToken ct)
    {
        var tournament = await TournamentAsync(tournamentId, ct);
        if (!IsPublic(tournament) || tournament.Status is TournamentStatus.Draft or TournamentStatus.Cancelled)
            throw new DomainException("tournament.not_found", "The tournament was not found.");
        return await PageAsync(tournamentId, null, beforeMessageId, limit, ct);
    }

    public async Task<TournamentChatPageDto> ListAccessibleAsync(Guid tournamentId, Guid actorUserId, Guid? beforeMessageId, int limit, CancellationToken ct)
    {
        await EnsureReadableAsync(tournamentId, actorUserId, ct);
        return await PageAsync(tournamentId, actorUserId, beforeMessageId, limit, ct);
    }

    public async Task<TournamentChatMessageDto> SendAsync(Guid tournamentId, Guid actorUserId, Guid commandId, string text, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational()
            ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct)
            : null;
        var tournament = await TournamentAsync(tournamentId, ct);
        if (tournament.Status is not (TournamentStatus.Scheduled or TournamentStatus.Running))
            throw new DomainException("tournament_chat.closed", "The tournament chat is read-only.");
        if (!await CanWriteAsync(tournamentId, actorUserId, ct))
            throw new DomainException("tournament_chat.access_denied", "Only active participants and tournament organizers can write in this chat.");

        var existing = await db.TournamentChatMessages.SingleOrDefaultAsync(x => x.TournamentId == tournamentId && x.AuthorUserId == actorUserId && x.CommandId == commandId, ct);
        if (existing is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return await MapAsync(existing, actorUserId, ct);
        }

        var lastSentAt = await db.TournamentChatMessages.AsNoTracking()
            .Where(x => x.TournamentId == tournamentId && x.AuthorUserId == actorUserId)
            .MaxAsync(x => (DateTimeOffset?)x.SentAtUtc, ct);
        if (lastSentAt is not null && clock.UtcNow - lastSentAt < TimeSpan.FromMilliseconds(750))
            throw new DomainException("tournament_chat.rate_limited", "Wait briefly before sending another message.");

        var message = TournamentChatMessage.Create(tournamentId, actorUserId, commandId, text, clock.UtcNow);
        db.TournamentChatMessages.Add(message);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        var dto = await MapAsync(message, actorUserId, ct);
        await realtime.PublishAsync(dto, "created", ct);
        return dto;
    }

    public async Task<TournamentChatMessageDto> DeleteAsync(Guid tournamentId, Guid messageId, Guid actorUserId, CancellationToken ct)
    {
        await TournamentAsync(tournamentId, ct);
        if (!await IsModeratorAsync(tournamentId, actorUserId, ct))
            throw new DomainException("tournament_chat.access_denied", "Only tournament organizers can moderate this chat.");
        var message = await db.TournamentChatMessages.SingleOrDefaultAsync(x => x.Id == messageId && x.TournamentId == tournamentId, ct)
            ?? throw new DomainException("tournament_chat.not_found", "The tournament chat message was not found.");
        message.Delete(actorUserId, clock.UtcNow);
        await db.SaveChangesAsync(ct);
        var dto = await MapAsync(message, actorUserId, ct);
        await realtime.PublishAsync(dto, "deleted", ct);
        return dto;
    }

    public Task EnsureRealtimeAccessAsync(Guid tournamentId, Guid actorUserId, CancellationToken ct) => EnsureReadableAsync(tournamentId, actorUserId, ct);

    private async Task<TournamentChatPageDto> PageAsync(Guid tournamentId, Guid? actorUserId, Guid? beforeMessageId, int limit, CancellationToken ct)
    {
        limit = Math.Clamp(limit <= 0 ? 50 : limit, 1, 100);
        var query = db.TournamentChatMessages.AsNoTracking().Where(x => x.TournamentId == tournamentId && x.SentAtUtc >= clock.UtcNow.AddDays(-RetentionDays));
        if (beforeMessageId is Guid before)
        {
            var cursor = await db.TournamentChatMessages.AsNoTracking().SingleOrDefaultAsync(x => x.Id == before && x.TournamentId == tournamentId, ct)
                ?? throw new DomainException("tournament_chat.cursor_not_found", "The tournament chat cursor was not found.");
            var sameTimeIds = await db.TournamentChatMessages.AsNoTracking()
                .Where(x => x.TournamentId == tournamentId && x.SentAtUtc == cursor.SentAtUtc)
                .OrderByDescending(x => x.Id).Select(x => x.Id).ToArrayAsync(ct);
            var cursorIndex = Array.IndexOf(sameTimeIds, cursor.Id);
            var olderSameTimeIds = cursorIndex < 0 ? [] : sameTimeIds.Skip(cursorIndex + 1).ToArray();
            query = query.Where(x => x.SentAtUtc < cursor.SentAtUtc || olderSameTimeIds.Contains(x.Id));
        }
        var rows = await query.OrderByDescending(x => x.SentAtUtc).ThenByDescending(x => x.Id).Take(limit + 1).ToArrayAsync(ct);
        var selected = rows.Take(limit).Reverse().ToArray();
        var canModerate = actorUserId is Guid actor && await IsModeratorAsync(tournamentId, actor, ct);
        var userIds = selected.Select(x => x.AuthorUserId).Distinct().ToArray();
        var users = await db.Users.AsNoTracking().Where(x => userIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var items = selected.Select(x => Map(x, users.GetValueOrDefault(x.AuthorUserId), canModerate)).ToArray();
        return new TournamentChatPageDto(items, rows.Length > limit && selected.Length > 0 ? selected[0].Id : null);
    }

    private async Task<TournamentChatMessageDto> MapAsync(TournamentChatMessage message, Guid actorUserId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().SingleAsync(x => x.Id == message.AuthorUserId, ct);
        return Map(message, user, await IsModeratorAsync(message.TournamentId, actorUserId, ct));
    }

    private static TournamentChatMessageDto Map(TournamentChatMessage message, UserAccount? user, bool canModerate) => new(
        message.Id, message.TournamentId, message.AuthorUserId, user?.DisplayName ?? "Usuario", user?.PublicAvatarUrl,
        message.IsDeleted ? null : message.Text, message.SentAtUtc, message.IsDeleted, canModerate);

    private async Task EnsureReadableAsync(Guid tournamentId, Guid actorUserId, CancellationToken ct)
    {
        var tournament = await TournamentAsync(tournamentId, ct);
        if (tournament.Status == TournamentStatus.Cancelled) throw new DomainException("tournament.not_found", "The tournament was not found.");
        if (IsPublic(tournament) || await HasPrivateAccessAsync(tournamentId, actorUserId, ct)) return;
        throw new DomainException("tournament.private_access_denied", "An invitation is required to access this private tournament.");
    }

    private async Task<bool> HasPrivateAccessAsync(Guid tournamentId, Guid actorUserId, CancellationToken ct) =>
        await db.TournamentParticipants.AsNoTracking().AnyAsync(x => x.TournamentId == tournamentId && x.UserId == actorUserId, ct)
        || await db.TournamentInvitations.AsNoTracking().AnyAsync(x => x.TournamentId == tournamentId && x.RedeemedByUserId == actorUserId && x.RevokedAtUtc == null, ct)
        || await IsModeratorAsync(tournamentId, actorUserId, ct);

    private async Task<bool> CanWriteAsync(Guid tournamentId, Guid actorUserId, CancellationToken ct) =>
        await db.TournamentParticipants.AsNoTracking().AnyAsync(x => x.TournamentId == tournamentId && x.UserId == actorUserId && x.Status == PublicationStatus.Active, ct)
        || await IsModeratorAsync(tournamentId, actorUserId, ct);

    private async Task<bool> IsModeratorAsync(Guid tournamentId, Guid actorUserId, CancellationToken ct)
    {
        var elevated = await db.UserRoles.AsNoTracking().AnyAsync(x => x.UserId == actorUserId && (x.Role == SystemRole.Administrator || x.Role == SystemRole.Architect || x.Role == SystemRole.DeveloperAdministrator), ct);
        if (elevated) return true;
        return await (from assignment in db.AcademyTournamentAssignments.AsNoTracking()
                      join academy in db.Academies.AsNoTracking() on assignment.AcademyId equals academy.Id
                      where assignment.TournamentId == tournamentId && academy.OwnerUserId == actorUserId
                      select assignment.TournamentId).AnyAsync(ct);
    }

    private async Task<Tournament> TournamentAsync(Guid id, CancellationToken ct) =>
        await db.Tournaments.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
        ?? throw new DomainException("tournament.not_found", "The tournament was not found.");

    private static bool IsPublic(Tournament tournament) => string.Equals(tournament.Visibility, "Public", StringComparison.OrdinalIgnoreCase);
}
