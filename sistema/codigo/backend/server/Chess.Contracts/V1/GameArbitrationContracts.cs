using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Chess.Contracts.V1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AdminGamePageDto(IReadOnlyCollection<AdminGameDto> Items, int TotalCount, int Page, int PageSize);

public sealed record AdminGameDto(
    Guid Id, Guid WhitePlayerId, Guid BlackPlayerId, string WhitePlayerName, string BlackPlayerName, string Variant, string TimeControl,
    string Status, bool IsClockPaused, DateTimeOffset? ClockPausedAtUtc, int ExpectedPly,
    long WhiteTimeMs, long BlackTimeMs, string? Result, DateTimeOffset CreatedAtUtc,
    DateTimeOffset? StartedAtUtc, DateTimeOffset? FinishedAtUtc, bool IsTournamentGame, string? TournamentName,
    string Origin = "Direct", string? TerminationReason = null);

public sealed record AdminGameDetailDto(
    AdminGameDto Game, string InitialFen, string CurrentFen, string Pgn,
    IReadOnlyCollection<GameMoveDto> Moves, IReadOnlyCollection<GameArbitrationActionDto> Actions);

public sealed record GameArbitrationActionDto(Guid Id, string Action, string Reason, string? Result, string AdministratorName, DateTimeOffset CreatedAtUtc);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record GameArbitrationReasonRequest([param: Required, StringLength(500, MinimumLength = 3)] string Reason);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ResolveAdministrativeGameRequest(
    [param: Required, RegularExpression("^(1-0|0-1|1/2-1/2)$")] string Result,
    [param: Required, StringLength(500, MinimumLength = 3)] string Reason);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ForfeitAdministrativeGameRequest(
    [param: Required] Guid LosingPlayerId,
    [param: Required, StringLength(500, MinimumLength = 3)] string Reason);
