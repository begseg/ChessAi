namespace Chess.Contracts.V1;

public sealed record ArenaTournamentStatusDto(Guid TournamentId, string Status, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, int ActiveLobbyPlayers, int ActiveGames);
public sealed record ArenaLobbyDto(Guid TournamentId, string Status, Guid? GameId, string? OpponentName, DateTimeOffset? HeartbeatAtUtc);
public sealed record MyArenaTournamentDto(Guid TournamentId, string Code, string Name, string GameMode, string Variant, int InitialSeconds, int IncrementSeconds, DateTimeOffset EndsAtUtc, string Status, decimal Score, int Rank, int ActivePlayers, ArenaLobbyDto Lobby);
