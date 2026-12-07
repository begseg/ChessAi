using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface IArenaTournamentService
{
    Task<ArenaTournamentStatusDto> StartAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken);
    Task<ArenaTournamentStatusDto> FinishAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken);
    Task<ArenaTournamentStatusDto> GetAdministrationStatusAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<MyArenaTournamentDto>> ListMineAsync(Guid userId, CancellationToken cancellationToken);
    Task<ArenaLobbyDto> HeartbeatAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken);
    Task<ArenaLobbyDto> GetLobbyAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken);
    Task LeaveAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken);
    Task<int> ExpireEndedAsync(CancellationToken cancellationToken);
    Task<int> ExpireInactiveLobbiesAsync(CancellationToken cancellationToken);
}
