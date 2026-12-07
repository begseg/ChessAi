using Chess.Contracts.V1;
using Chess.Domain.Games;

namespace Chess.Application.Abstractions;

public interface ITournamentOperationsService
{
    Task<TournamentRoundDto> StartAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken);
    Task CancelAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken);
    Task<TournamentRoundDto> GenerateNextRoundAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken);
    Task<TournamentPairingCommandDto> PairAsync(Guid tournamentId, Guid actorUserId, CancellationToken cancellationToken);
    Task<TournamentRoundDto?> GetCurrentRoundAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<TournamentRoundDto>> GetRoundsAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<TournamentStandingDto>> GetStandingsAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentLiveStateDto> GetLiveStateAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentRoundDto?> GetCurrentRoundForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<TournamentStandingDto>> GetStandingsForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentLiveStateDto> GetLiveStateForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentLiveStateDto> HeartbeatLobbyAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken);
    Task LeaveLobbyAsync(Guid tournamentId, Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<TournamentParticipantAdministrationDto>> GetParticipantsForAdministrationAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentAdministrationOverviewDto> GetAdministrationOverviewAsync(Guid tournamentId, CancellationToken cancellationToken);
    Task<TournamentSpectatorGameDto?> GetSpectatorGameAsync(Guid tournamentId, Guid gameId, CancellationToken cancellationToken);
    Task<TournamentSpectatorGameDto?> GetSpectatorGameForAdministrationAsync(Guid tournamentId, Guid gameId, CancellationToken cancellationToken);
    Task SettleCompletedGameAsync(Game game, CancellationToken cancellationToken);
}
