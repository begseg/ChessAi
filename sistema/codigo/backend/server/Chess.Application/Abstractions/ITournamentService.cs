using Chess.Contracts.V1;

namespace Chess.Application.Abstractions;

public interface ITournamentService
{
    Task<IReadOnlyCollection<PublicTournamentDto>> ListPublicAsync(PublicTournamentSearchQueryDto query, CancellationToken ct);
    Task<PublicTournamentDto?> GetPublicAsync(Guid tournamentId, CancellationToken ct);
    Task<PublicTournamentDto> GetAccessibleAsync(Guid tournamentId, Guid userId, CancellationToken ct);
    Task<IReadOnlyCollection<PublicTournamentDto>> ListMineAsync(Guid userId, CancellationToken ct);
    Task EnsureCanAccessAsync(Guid tournamentId, Guid userId, CancellationToken ct);
    Task<TournamentInvitationDto> RedeemInvitationAsync(Guid tournamentId, Guid userId, string code, CancellationToken ct);
    Task<TournamentInvitationDto> CreateInvitationAsync(Guid tournamentId, Guid actorUserId, int expiresInHours, CancellationToken ct);
    Task<IReadOnlyCollection<TournamentInvitationDto>> ListInvitationsAsync(Guid tournamentId, CancellationToken ct);
    Task RevokeInvitationAsync(Guid tournamentId, Guid invitationId, CancellationToken ct);
    Task<PublicTournamentDto> PublishAsync(Guid tournamentId, CancellationToken ct);
    Task<TournamentRegistrationStatusDto> GetRegistrationStatusAsync(Guid tournamentId, Guid userId, CancellationToken ct);
    Task<TournamentRegistrationDto> RegisterAsync(Guid tournamentId, Guid userId, CancellationToken ct);
    Task<TournamentRegistrationDto> WithdrawAsync(Guid tournamentId, Guid userId, CancellationToken ct);
}
