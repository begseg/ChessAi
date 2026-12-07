namespace Chess.Contracts.V1;

public sealed record PublicTournamentDto(
    Guid Id,
    string Code,
    string Name,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    string Type,
    string GameMode,
    string Variant,
    int InitialSeconds,
    int IncrementSeconds,
    int Rounds,
    decimal MinimumRating,
    decimal MaximumRating,
    int MinimumPlayers,
    int MaximumPlayers,
    int RegisteredPlayers,
    string Status,
    string Visibility = "Public",
    bool IsRegistered = false,
    string? AccessKind = null);

public sealed record PublicTournamentSearchQueryDto(string? Search, string? Type, string? GameMode, DateOnly? StartsOn);

public sealed record TournamentRegistrationDto(Guid TournamentId, Guid ParticipantId, int RegisteredPlayers, int MaximumPlayers);
public sealed record TournamentRegistrationStatusDto(
    Guid TournamentId,
    bool IsRegistered,
    Guid? ParticipantId,
    int RegisteredPlayers,
    int MaximumPlayers,
    int PlayerRating,
    decimal MinimumRating,
    decimal MaximumRating,
    bool CanRegister,
    string? ReasonCode,
    int CompletedGames = 0,
    int MinimumGames = 0,
    bool CanWithdraw = false,
    string? ReasonDetail = null,
    string? ConflictingTournamentCode = null);
public sealed record RedeemTournamentInvitationRequest(string Code);
public sealed record CreateTournamentInvitationRequest(int ExpiresInHours = 72);
public sealed record TournamentInvitationDto(Guid Id, Guid TournamentId, string? Code, string LinkPath, DateTimeOffset ExpiresAtUtc, Guid? RedeemedByUserId, DateTimeOffset? RedeemedAtUtc, bool IsRevoked);
