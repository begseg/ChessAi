using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface ITournamentChatService
{
    Task<TournamentChatPageDto> ListPublicAsync(Guid tournamentId, Guid? beforeMessageId, int limit, CancellationToken cancellationToken);
    Task<TournamentChatPageDto> ListAccessibleAsync(Guid tournamentId, Guid actorUserId, Guid? beforeMessageId, int limit, CancellationToken cancellationToken);
    Task<TournamentChatMessageDto> SendAsync(Guid tournamentId, Guid actorUserId, Guid commandId, string text, CancellationToken cancellationToken);
    Task<TournamentChatMessageDto> DeleteAsync(Guid tournamentId, Guid messageId, Guid actorUserId, CancellationToken cancellationToken);
    Task EnsureRealtimeAccessAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken);
}

public interface ITournamentChatRealtimePublisher
{
    Task PublishAsync(TournamentChatMessageDto message, string change, CancellationToken cancellationToken);
}
