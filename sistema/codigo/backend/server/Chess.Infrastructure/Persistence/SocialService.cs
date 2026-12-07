using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class SocialService(ChessDbContext db, IClock clock) : ISocialService
{
    public async Task<IReadOnlyCollection<FriendDto>> ListFriendsAsync(Guid actorUserId, CancellationToken ct)
    {
        await RequireActiveActorAsync(actorUserId, ct);
        return await ListFriendRowsAsync(actorUserId, null, ct);
    }

    public async Task<FriendCandidatePageDto> ListCandidatesAsync(Guid actorUserId, string? search, int page, int pageSize, CancellationToken ct)
    {
        await RequireActiveActorAsync(actorUserId, ct);
        var normalized = search?.Trim();
        var resolvedPage = Math.Clamp(page, 1, 1_000);
        var resolvedPageSize = Math.Clamp(pageSize, 5, 20);
        if (string.IsNullOrEmpty(normalized)) return new FriendCandidatePageDto([], resolvedPage, resolvedPageSize, 0, 0);
        if (normalized.Length is < 2 or > 80) throw new DomainException("social.invalid_search", "The friend search must contain between 2 and 80 characters.");
        var query = db.Users.AsNoTracking().Where(user => user.IsActive && user.Id != actorUserId
            && !db.UserFriends.Any(friend =>
                (friend.UserId == actorUserId && friend.FriendUserId == user.Id)
                || (friend.UserId == user.Id && friend.FriendUserId == actorUserId))
            && !db.UserFriendRequests.Any(request =>
                (request.RequesterUserId == actorUserId && request.RecipientUserId == user.Id)
                || (request.RequesterUserId == user.Id && request.RecipientUserId == actorUserId))
            && !db.UserChallengeBlocks.Any(block => (block.UserId == actorUserId && block.BlockedUserId == user.Id) || (block.UserId == user.Id && block.BlockedUserId == actorUserId))
            && user.DisplayName.Contains(normalized));
        var totalCount = await query.CountAsync(ct);
        var users = await query.OrderBy(user => user.DisplayName).ThenBy(user => user.Id).Skip((resolvedPage - 1) * resolvedPageSize).Take(resolvedPageSize).ToArrayAsync(ct);
        return new FriendCandidatePageDto(users.Select(user => new FriendCandidateDto(user.Id, user.DisplayName, user.PublicAvatarUrl)).ToArray(), resolvedPage, resolvedPageSize, totalCount, totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)resolvedPageSize));
    }

    public async Task<IReadOnlyCollection<FriendRequestDto>> ListFriendRequestsAsync(Guid actorUserId, CancellationToken ct)
    {
        await RequireActiveActorAsync(actorUserId, ct);
        return await MapFriendRequestsAsync(db.UserFriendRequests.AsNoTracking()
            .Where(request => request.RequesterUserId == actorUserId || request.RecipientUserId == actorUserId)
            .OrderByDescending(request => request.CreatedAtUtc), actorUserId, ct);
    }

    public async Task<FriendRequestDto> SendFriendRequestAsync(Guid actorUserId, AddFriendRequest request, CancellationToken ct)
    {
        await RequireActiveActorAsync(actorUserId, ct);
        if (request.UserId == actorUserId) throw new DomainException("social.invalid_friend", "You cannot add yourself as a friend.");
        if (!await db.Users.AsNoTracking().AnyAsync(user => user.Id == request.UserId && user.IsActive, ct)) throw new DomainException("social.friend_not_found", "The selected user is not available.");
        if (await db.UserChallengeBlocks.AsNoTracking().AnyAsync(block => (block.UserId == actorUserId && block.BlockedUserId == request.UserId) || (block.UserId == request.UserId && block.BlockedUserId == actorUserId), ct))
            throw new DomainException("social.friend_blocked", "This player is not available for a friend relation.");
        var existingFriend = await db.UserFriends.AsNoTracking().AnyAsync(friend =>
            (friend.UserId == actorUserId && friend.FriendUserId == request.UserId)
            || (friend.UserId == request.UserId && friend.FriendUserId == actorUserId), ct);
        if (existingFriend) throw new DomainException("social.friend_exists", "The selected user is already your friend.");

        var existingRequest = await db.UserFriendRequests.FirstOrDefaultAsync(item =>
            (item.RequesterUserId == actorUserId && item.RecipientUserId == request.UserId)
            || (item.RequesterUserId == request.UserId && item.RecipientUserId == actorUserId), ct);
        if (existingRequest is null)
        {
            existingRequest = UserFriendRequest.Create(actorUserId, request.UserId, clock.UtcNow);
            db.UserFriendRequests.Add(existingRequest);
            var actorName = await db.Users.AsNoTracking().Where(user => user.Id == actorUserId).Select(user => user.DisplayName).SingleAsync(ct);
            var notification = Chess.Domain.Academy.UserNotification.Create(request.UserId, "social.friend_request", "Nueva solicitud de amistad", $"{actorName} quiere agregarte como amigo.", $"/mensajes?tab=amigos&friendRequestId={existingRequest.Id}", clock.UtcNow);
            db.UserNotifications.Add(notification);
            db.NotificationOutboxMessages.Add(Chess.Domain.Academy.NotificationOutboxMessage.Create(notification, clock.UtcNow));
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException exception) when (IsDuplicateFriendRequest(exception))
            {
                db.ChangeTracker.Clear();
                existingRequest = await db.UserFriendRequests.AsNoTracking().SingleOrDefaultAsync(item =>
                    (item.RequesterUserId == actorUserId && item.RecipientUserId == request.UserId)
                    || (item.RequesterUserId == request.UserId && item.RecipientUserId == actorUserId), ct)
                    ?? throw new DomainException("social.friend_request_conflict", "The friend request could not be recovered after a concurrent update.");
            }
        }
        return (await MapFriendRequestsAsync(db.UserFriendRequests.AsNoTracking().Where(item => item.Id == existingRequest.Id), actorUserId, ct)).Single();
    }

    public async Task<FriendDto> AcceptFriendRequestAsync(Guid actorUserId, Guid requestId, CancellationToken ct)
    {
        await RequireActiveActorAsync(actorUserId, ct);
        var request = await db.UserFriendRequests.SingleOrDefaultAsync(item => item.Id == requestId, ct)
            ?? throw new DomainException("social.friend_request_not_found", "The friend request is no longer available.");
        if (request.RecipientUserId != actorUserId) throw new DomainException("social.friend_request_forbidden", "Only the recipient can accept this friend request.");

        var exists = await db.UserFriends.AnyAsync(friend =>
            (friend.UserId == request.RequesterUserId && friend.FriendUserId == request.RecipientUserId)
            || (friend.UserId == request.RecipientUserId && friend.FriendUserId == request.RequesterUserId), ct);
        if (!exists) db.UserFriends.Add(UserFriend.Create(request.RequesterUserId, request.RecipientUserId, clock.UtcNow));
        db.UserFriendRequests.Remove(request);
        await db.SaveChangesAsync(ct);
        return (await ListFriendRowsAsync(actorUserId, request.RequesterUserId, ct)).Single();
    }

    public async Task DeclineFriendRequestAsync(Guid actorUserId, Guid requestId, CancellationToken ct)
    {
        await RequireActiveActorAsync(actorUserId, ct);
        var request = await db.UserFriendRequests.SingleOrDefaultAsync(item => item.Id == requestId, ct);
        if (request is null) return;
        if (request.RecipientUserId != actorUserId) throw new DomainException("social.friend_request_forbidden", "Only the recipient can decline this friend request.");
        db.UserFriendRequests.Remove(request);
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveFriendAsync(Guid actorUserId, Guid friendUserId, CancellationToken ct)
    {
        await RequireActiveActorAsync(actorUserId, ct);
        var relations = await db.UserFriends.Where(friend =>
            (friend.UserId == actorUserId && friend.FriendUserId == friendUserId)
            || (friend.UserId == friendUserId && friend.FriendUserId == actorUserId)).ToArrayAsync(ct);
        if (relations.Length == 0) return;
        db.UserFriends.RemoveRange(relations);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent idempotent delete may already have removed the
            // durable edge. Any surviving orientation is an actual failure.
            db.ChangeTracker.Clear();
            if (await db.UserFriends.AsNoTracking().AnyAsync(friend =>
                (friend.UserId == actorUserId && friend.FriendUserId == friendUserId)
                || (friend.UserId == friendUserId && friend.FriendUserId == actorUserId), ct)) throw;
        }
    }

    private async Task RequireActiveActorAsync(Guid actorUserId, CancellationToken ct)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(user => user.Id == actorUserId && user.IsActive, ct)) throw new DomainException("identity.invalid_session", "The current session is invalid.");
    }

    private async Task<IReadOnlyCollection<FriendDto>> ListFriendRowsAsync(Guid actorUserId, Guid? friendUserId, CancellationToken ct)
    {
        var relations = db.UserFriends.AsNoTracking().Where(relation => relation.UserId == actorUserId || relation.FriendUserId == actorUserId);
        if (friendUserId.HasValue) relations = relations.Where(relation =>
            (relation.UserId == actorUserId && relation.FriendUserId == friendUserId.Value)
            || (relation.UserId == friendUserId.Value && relation.FriendUserId == actorUserId));
        var rows = await (from relation in relations
                          let counterpartUserId = relation.UserId == actorUserId ? relation.FriendUserId : relation.UserId
                          join user in db.Users.AsNoTracking() on counterpartUserId equals user.Id
                          join rating in db.PlayerRatings.AsNoTracking() on user.Id equals rating.UserId into ratings
                          from rating in ratings.DefaultIfEmpty()
                          where user.IsActive
                          orderby relation.CreatedAtUtc descending, user.DisplayName
                          select new { User = user, Rating = (int?)rating.Rating, relation.CreatedAtUtc }).ToArrayAsync(ct);
        var uniqueRows = rows.GroupBy(row => row.User.Id).Select(group => group.OrderByDescending(row => row.CreatedAtUtc).First()).ToArray();
        var friendIds = uniqueRows.Select(row => row.User.Id).ToArray();
        var now = clock.UtcNow;
        var onlineFriendIds = friendIds.Length == 0
            ? []
            : await db.RefreshSessions.AsNoTracking()
                .Where(session => friendIds.Contains(session.UserId)
                    && session.RevokedAtUtc == null
                    && session.ExpiresAtUtc > now)
                .Select(session => session.UserId)
                .Distinct()
                .ToArrayAsync(ct);
        var onlineFriends = onlineFriendIds.ToHashSet();
        return uniqueRows.Select(row => new FriendDto(
            row.User.Id,
            row.User.DisplayName,
            row.User.PublicAvatarUrl,
            row.Rating ?? PlayerRating.InitialRating,
            row.CreatedAtUtc,
            onlineFriends.Contains(row.User.Id))).ToArray();
    }

    private async Task<IReadOnlyCollection<FriendRequestDto>> MapFriendRequestsAsync(IQueryable<UserFriendRequest> query, Guid actorUserId, CancellationToken ct)
    {
        return await (from request in query
                      join requester in db.Users.AsNoTracking() on request.RequesterUserId equals requester.Id
                      join recipient in db.Users.AsNoTracking() on request.RecipientUserId equals recipient.Id
                      select new FriendRequestDto(request.Id, requester.Id, requester.DisplayName, requester.PublicAvatarUrl, recipient.Id, recipient.DisplayName, recipient.PublicAvatarUrl, request.CreatedAtUtc, request.RecipientUserId == actorUserId)).ToArrayAsync(ct);
    }

    private static bool IsDuplicateFriendRequest(DbUpdateException exception) =>
        exception.ToString().Contains("IX_UserFriendRequests_PairFirstUserId_PairSecondUserId", StringComparison.OrdinalIgnoreCase);
}
