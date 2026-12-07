namespace Chess.Contracts.V1;

public sealed record TournamentPairingDto(Guid Id, Guid WhiteUserId, string WhiteName, Guid? BlackUserId, string? BlackName, Guid? GameId, string? Result, decimal WhiteScore, decimal BlackScore, bool IsCompleted);
public sealed record TournamentRoundDto(Guid Id, int Number, string Status, IReadOnlyCollection<TournamentPairingDto> Pairings);
public sealed record TournamentStandingDto(int Rank, Guid UserId, string DisplayName, decimal Score, decimal Buchholz, int Wins, int Draws, int Losses, int Rating);
/// <summary>Administrative projection of every registration, including withdrawn players.</summary>
public sealed record TournamentParticipantAdministrationDto(Guid UserId, string DisplayName, string? AvatarUrl, string Status, int Rank, decimal Score, int Wins, int Draws, int Losses, int Streak, int Rating, bool IsInArenaLobby, bool HasActiveArenaGame);
public sealed record TournamentAdministrationOverviewDto(Guid TournamentId, string Code, string Name, string Type, string Status, string Visibility, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, int MinimumPlayers, int RegisteredPlayers, int ActiveParticipants, int ConfiguredRounds, int CompletedRounds, int TotalPairings, int CompletedPairings, bool CanStart, bool CanGenerateNextRound, string? BlockingReason, IReadOnlyCollection<TournamentRoundDto> Rounds);
public sealed record TournamentPairingCommandDto(TournamentRoundDto Round, string Outcome, bool CreatedNewRound);
public sealed record TournamentSpectatorMoveDto(int Ply, string San, string FenAfter, DateTimeOffset CreatedAtUtc);
public sealed record TournamentSpectatorGameDto(Guid Id, string WhiteName, string BlackName, string Variant, string TimeControl, string Status, string InitialFen, string CurrentFen, string Pgn, int ExpectedPly, long Revision, string? Result, long WhiteTimeMs, long BlackTimeMs, IReadOnlyCollection<TournamentSpectatorMoveDto> Moves, int SpectatorDelaySeconds, DateTimeOffset? NextVisibleAtUtc);
public sealed record TournamentSpectatorChangeDto(Guid GameId, long Revision);
/// <summary>One participant in the consolidated live tournament projection, equivalent to the legacy live-state row.</summary>
public sealed record TournamentLivePlayerDto(Guid UserId, string DisplayName, string? AvatarUrl, string Status, int Rank, decimal Score, int Wins, int Draws, int Losses, int Streak, int Rating, bool IsInArenaLobby, DateTimeOffset? ArenaLobbyHeartbeatAtUtc, Guid? ActiveGameId);
/// <summary>One active board in the consolidated live tournament projection.</summary>
public sealed record TournamentLiveGameDto(Guid GameId, int RoundNumber, Guid WhiteUserId, string WhiteName, int WhiteRating, Guid BlackUserId, string BlackName, int BlackRating, string Status, int ExpectedPly, long Revision, long WhiteTimeMs, long BlackTimeMs, DateTimeOffset? StartedAtUtc, string SpectatorPath);
/// <summary>A single recoverable snapshot used by the tournament lobby and live panel.</summary>
public sealed record TournamentLiveStateDto(Guid TournamentId, string Status, DateTimeOffset GeneratedAtUtc, int RegisteredPlayers, int ActiveParticipants, int PlayersInLobby, int ActiveGames, int CompletedGames, int TotalMoves, IReadOnlyCollection<TournamentLivePlayerDto> Players, IReadOnlyCollection<TournamentLiveGameDto> Games);
public sealed record SendTournamentChatMessageRequest(Guid CommandId, string Text);
public sealed record TournamentChatMessageDto(Guid Id, Guid TournamentId, Guid AuthorUserId, string AuthorName, string? AuthorAvatarUrl, string? Text, DateTimeOffset SentAtUtc, bool IsDeleted, bool CanModerate);
public sealed record TournamentChatPageDto(IReadOnlyCollection<TournamentChatMessageDto> Items, Guid? NextBeforeMessageId);
public sealed record TournamentChatChangeDto(Guid TournamentId, Guid MessageId, string Change);
