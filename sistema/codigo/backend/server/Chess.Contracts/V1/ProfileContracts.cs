namespace Chess.Contracts.V1;

public sealed record ProfileRhythmActivityDto(string Key, string Name, int GamesPlayed);

/// <summary>Durable rating state for one legacy game-speed type.</summary>
public sealed record ProfileRatingPoolDto(string Key, string Name, int Rating, int GamesPlayed, bool HasRecord);

public sealed record ProfileRecentGameDto(
    Guid GameId,
    string OpponentName,
    string Result,
    string Score,
    int MoveCount,
    DateTimeOffset FinishedAtUtc,
    int? RatingAfter);

public sealed record ProfileTournamentTrophyDto(
    Guid TournamentId,
    string TournamentName,
    int Rank,
    decimal Score,
    DateTimeOffset FinishedAtUtc);

public sealed record ProfileTournamentParticipationDto(
    Guid TournamentId,
    string TournamentName,
    string TournamentStatus,
    string ParticipantStatus,
    string Type,
    string GameMode,
    string Variant,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    decimal Score,
    int? Rank);

public sealed record ProfileAcademyMembershipDto(
    Guid AcademyId,
    string AcademyName,
    string? AcademyLogoPath,
    string Relationship,
    DateTimeOffset JoinedAtUtc);

public sealed record ProfileCourseEnrollmentDto(
    Guid EnrollmentId,
    Guid AcademyId,
    string AcademyName,
    Guid CourseId,
    string CourseName,
    Guid OfferingId,
    string OfferingName,
    string Status,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    DateTimeOffset EnrolledAtUtc,
    int AvailableSessions);

/// <summary>Private, self-only projection used by the frontoffice progress dashboard.</summary>
public sealed record ProfileDashboardDto(
    string DisplayName,
    string UserName,
    string Email,
    string FirstName,
    string LastName,
    Guid? CountryId,
    string? CountryName,
    string? CountryFlagPath,
    string? DocumentType,
    string? DocumentNumber,
    string? PhoneNumber,
    string? AvatarUrl,
    DateTimeOffset MemberSinceUtc,
    int Followers,
    int FriendCount,
    int CompletedGames,
    int CompletedLessons,
    PersonalRatingDto StandardRating,
    IReadOnlyCollection<ProfileRhythmActivityDto> RhythmActivity,
    IReadOnlyCollection<ProfileRatingPoolDto> RatingPools,
    IReadOnlyCollection<ProfileRecentGameDto> RecentGames,
    IReadOnlyCollection<ProfileTournamentTrophyDto> TournamentTrophies,
    IReadOnlyCollection<ProfileTournamentParticipationDto> TournamentParticipations,
    IReadOnlyCollection<ProfileAcademyMembershipDto> AcademyMemberships,
    IReadOnlyCollection<ProfileCourseEnrollmentDto> CourseEnrollments);
