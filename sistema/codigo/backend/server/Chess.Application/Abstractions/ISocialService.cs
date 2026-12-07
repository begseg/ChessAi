using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface ISocialService
{
    Task<IReadOnlyCollection<FriendDto>> ListFriendsAsync(Guid actorUserId, CancellationToken ct);
    Task<FriendCandidatePageDto> ListCandidatesAsync(Guid actorUserId, string? search, int page, int pageSize, CancellationToken ct);
    Task<IReadOnlyCollection<FriendRequestDto>> ListFriendRequestsAsync(Guid actorUserId, CancellationToken ct);
    Task<FriendRequestDto> SendFriendRequestAsync(Guid actorUserId, AddFriendRequest request, CancellationToken ct);
    Task<FriendDto> AcceptFriendRequestAsync(Guid actorUserId, Guid requestId, CancellationToken ct);
    Task DeclineFriendRequestAsync(Guid actorUserId, Guid requestId, CancellationToken ct);
    Task RemoveFriendAsync(Guid actorUserId, Guid friendUserId, CancellationToken ct);
}
