using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Chess.Contracts.V1;

/// <summary>Privacy-safe candidate for a direct challenge. It never exposes email, session metadata or a busy player.</summary>
public sealed record PlayerDirectoryEntryDto(Guid UserId, string DisplayName, bool IsOnline);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateGameChallengeRequest([param: Required] Guid OpponentUserId, [param: Required, RegularExpression("^[0-9]{1,3}\\+[0-9]{1,3}$")] string TimeControl, [param: RegularExpression("^[a-z0-9]{3,40}$")] string? Variant = null, [param: StringLength(200)] string? InitialFen = null);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CreateOpenGameChallengeRequest(
    [param: Required, RegularExpression("^[0-9]{1,3}\\+[0-9]{1,3}$")] string TimeControl,
    [param: RegularExpression("^[a-z0-9]{3,40}$")] string? Variant = null,
    [param: Range(-3000, 0)] int? MinimumRatingDelta = null,
    [param: Range(0, 3000)] int? MaximumRatingDelta = null);
public sealed record GameChallengeDto(Guid Id, Guid ChallengerUserId, string ChallengerName, Guid? OpponentUserId, string? OpponentName, string TimeControl, string Variant, string Status, Guid? GameId, Guid? RematchOfGameId, DateTimeOffset CreatedAtUtc, DateTimeOffset ExpiresAtUtc, DateTimeOffset? RespondedAtUtc, string? AdministrativeCancellationReason = null, string? AdministrativelyCancelledByName = null, string? InitialFen = null, int? MinimumRating = null, int? MaximumRating = null, bool IsOpen = false);
public sealed record CancelAdministrativeGameChallengeRequest([param: Required, MinLength(3), MaxLength(500)] string Reason);
public sealed record ExpireGameChallengesResultDto(int ExpiredCount);
public sealed record JoinMatchmakingRequest(
    [param: Required, RegularExpression("^[0-9]{1,3}\\+[0-9]{1,3}$")] string TimeControl,
    [param: RegularExpression("^[a-z0-9]{3,40}$")] string? Variant = null,
    [param: Range(-3000, 0)] int? MinimumRatingDelta = null,
    [param: Range(0, 3000)] int? MaximumRatingDelta = null);
public sealed record MatchmakingTicketDto(Guid Id, string TimeControl, string Variant, string Status, Guid? GameId, DateTimeOffset CreatedAtUtc, DateTimeOffset ExpiresAtUtc, DateTimeOffset? ResolvedAtUtc, int? MinimumRating = null, int? MaximumRating = null);
