using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Chess.Contracts.V1;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateGameRequest(
    [param: Required] Guid OpponentId,
    [param: Required, RegularExpression("^[0-9]{1,3}\\+[0-9]{1,3}$")] string TimeControl,
    [param: RegularExpression("^[a-z0-9]{3,40}$")] string? Variant = null,
    Guid? CommandId = null,
    [param: StringLength(200)] string? InitialFen = null);

public sealed record MakeGameMoveRequest(
    [param: Required] Guid CommandId,
    [param: Range(0, int.MaxValue)] int ExpectedPly,
    [param: Required, RegularExpression("^[a-h][1-8]$")] string From,
    [param: Required, RegularExpression("^[a-h][1-8]$")] string To,
    [param: RegularExpression("^[qQrRbBnN]$")] string? Promotion);

public sealed record GameMoveDto(
    int Ply,
    Guid PlayerId,
    string From,
    string To,
    string? Promotion,
    string San,
    string FenAfter,
    DateTimeOffset CreatedAtUtc);

/// <summary>
/// Public presentation data for a participant in a game visible only to its participants.
/// The account id remains the authorization key; display data is intentionally a projection.
/// </summary>
public sealed record GameParticipantDto(
    Guid UserId,
    string DisplayName,
    string? AvatarUrl);

/// <summary>
/// Non-sensitive board presentation choices exchanged only in a private game snapshot.
/// Account/session data and local-only accessibility preferences are deliberately excluded.
/// </summary>
public sealed record GameBoardAppearanceDto(
    Guid? BoardThemeId,
    Guid? BoardBorderThemeId,
    Guid? PieceCollectionId,
    Guid? PieceVariantId,
    decimal PieceSize,
    string BoardCoordinates);

public sealed record GameRatingChangeDto(
    int PreviousRating,
    int NewRating,
    int Delta);

public sealed record GameDto(
    Guid Id,
    Guid WhitePlayerId,
    Guid BlackPlayerId,
    GameParticipantDto WhitePlayer,
    GameParticipantDto BlackPlayer,
    GameBoardAppearanceDto WhiteBoardAppearance,
    GameBoardAppearanceDto BlackBoardAppearance,
    string Variant,
    string TimeControl,
    string Origin,
    bool IsRated,
    Guid? TournamentId,
    string? TournamentName,
    string Status,
    string InitialFen,
    string CurrentFen,
    string Pgn,
    int ExpectedPly,
    string ActiveColor,
    DateTimeOffset? LastMoveAtUtc,
    long Revision,
    string? Result,
    string? TerminationReason,
    Guid? DrawOfferByPlayerId,
    DateTimeOffset? DrawOfferCreatedAtUtc,
    long WhiteTimeMs,
    long BlackTimeMs,
    DateTimeOffset ClockStartedAtUtc,
    bool IsClockPaused,
    DateTimeOffset? ClockPausedAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? FinishedAtUtc,
    IReadOnlyCollection<GameMoveDto> Moves,
    GameRatingChangeDto? WhiteRatingChange = null,
    GameRatingChangeDto? BlackRatingChange = null);

public sealed record GameVariantDto(string Code, string Name, string Description, bool IsActive, bool IsRulesComplete, bool SupportsChallenges, bool SupportsMatchmaking, bool IsRated);

/// <summary>Ephemeral participant-only message. Like legacy game chat, this is not a game-history record.</summary>
public sealed record GameChatMessageDto(Guid GameId, Guid SenderUserId, string SenderName, string Text, DateTimeOffset SentAtUtc);
