namespace Chess.Contracts.V1;

public sealed record AdminSummaryDto(int ActiveUsers, int TotalUsers, int ActiveGames, int OpenChallenges);

public sealed record AdminRequestMetricBucketDto(string Method, string Route, int StatusCode, long Count, long ServerErrors, double AverageDurationMilliseconds, long MaximumDurationMilliseconds);

public sealed record AdminOperationalMetricsDto(DateTimeOffset StartedAtUtc, long TotalRequests, long ServerErrors, IReadOnlyCollection<AdminRequestMetricBucketDto> Buckets);
public sealed record DatabaseSchemaStatusDto(bool CanConnect, bool IsRelational, int AppliedMigrationCount, int PendingMigrationCount);
public sealed record NotificationOutboxStatusDto(int PendingCount, int DeferredRetryCount, int LeasedCount, int DeliveredCount, int FailedAttemptCount, DateTimeOffset? OldestPendingAtUtc);
public sealed record AdminHealthCheckItemDto(string Name, string Status, string? Description);
public sealed record AdminHealthStatusDto(string Status, IReadOnlyCollection<AdminHealthCheckItemDto> Checks);
public sealed record AdminRecoveryReadinessDto(bool CanConnect, bool IsLocalDatabase, bool HasPendingMigrations, bool CanCreateTemporaryDatabase, bool RecoveryDrillReady, IReadOnlyCollection<string> BlockingReasons);
public sealed record TournamentOperationalAlertDto(string Code, string Severity, int Count, string RecoveryAction);
public sealed record TournamentOperationalReadinessDto(
    DateTimeOffset ObservedAtUtc,
    int RunningTournaments,
    int ActiveTournamentGames,
    int StaleArenaLobbies,
    int OrphanedArenaGameReferences,
    int RunningSwissWithoutActiveRound,
    int ActiveRoundsWithoutOpenPairings,
    string Status,
    IReadOnlyCollection<TournamentOperationalAlertDto> Alerts);
public sealed record TechnicalApplicationStatusDto(string Environment, string ApplicationVersion, string Runtime, bool IsDevelopment);
public sealed record TechnicalEntityCatalogItemDto(string Code, string Name, string Description, string Access, string Route);

public sealed record AdminUserDto(
    Guid Id,
    string Email,
    string DisplayName,
    bool IsActive,
    IReadOnlyCollection<string> Roles,
    DateTimeOffset CreatedAtUtc,
    string UserName = "",
    string? AvatarUrl = null,
    bool IsEmailConfirmed = false,
    DateTimeOffset? LastLoginAtUtc = null);
public sealed record AdminUserPageDto(IReadOnlyCollection<AdminUserDto> Items, int Page, int PageSize, int TotalCount, int TotalPages);
public sealed record UpdateUserRolesRequest(IReadOnlyCollection<string> Roles);
public sealed record UpdateUserStatusRequest(bool IsActive, string? Reason = null, DateTimeOffset? ReactivateAtUtc = null);
public sealed record AdminRoleDto(string Code, string Name, string Description, bool IsBaseRole, int MemberCount);
public sealed record AdminRoleDetailDto(string Code, string Name, string Description, bool IsBaseRole, IReadOnlyCollection<AdminUserDto> Members, IReadOnlyCollection<string> Accesses);
public sealed record UpdateRoleMemberRequest(bool IsMember);
