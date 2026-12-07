using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Backoffice;
using Chess.Domain.Competition;
using Chess.Domain.Games;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

/// <summary>Projects only the signed-in player's durable progress. It never exposes another player's private profile.</summary>
internal sealed class ProfileDashboardService(ChessDbContext db, ITournamentOperationsService tournaments) : IProfileDashboardService
{
    private static readonly (string Key, string Name, string TypeCode)[] RatingPools =
    [
        ("bullet", "Bala", "3"),
        ("blitz", "Blitz", "1"),
        ("rapid", "Rápidas", "2"),
        ("classical", "Clásica", "4")
    ];

    public async Task<ProfileDashboardDto> GetOwnDashboardAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.AsNoTracking()
            .Where(item => item.Id == userId && item.IsActive)
            .Select(item => new
            {
                item.Id,
                item.DisplayName,
                item.UserName,
                item.Email,
                item.FirstName,
                item.LastName,
                item.CountryId,
                item.DocumentType,
                item.DocumentNumber,
                item.PhoneNumber,
                item.AvatarUrl,
                item.CreatedAtUtc
            })
            .SingleOrDefaultAsync(cancellationToken)
            ?? throw new DomainException("identity.invalid_session", "The current session is invalid.");

        var avatarUrl = ManagedAvatarPath(user.Id, user.AvatarUrl);
        var country = user.CountryId is null
            ? null
            : await db.ReferenceCountries.AsNoTracking()
                .Where(item => item.Id == user.CountryId && item.IsActive)
                .Select(item => new { item.Name, item.FlagImagePath })
                .SingleOrDefaultAsync(cancellationToken);

        var rating = await db.PlayerRatings.AsNoTracking()
            .Where(item => item.UserId == userId)
            .Select(item => new PersonalRatingDto(item.Rating, item.GamesPlayed, item.UpdatedAtUtc))
            .SingleOrDefaultAsync(cancellationToken)
            ?? new PersonalRatingDto(PlayerRating.InitialRating, 0, null);

        var rhythmCounts = await db.Games.AsNoTracking()
            .Where(item => item.Status == GameStatus.Finished && (item.WhitePlayerId == userId || item.BlackPlayerId == userId))
            .GroupBy(item => item.TimeControl)
            .Select(group => new { TimeControl = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);
        var countsByRhythm = rhythmCounts
            .GroupBy(item => ClassifyRhythm(item.TimeControl), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Count), StringComparer.Ordinal);
        var ratingContexts = await db.PlayerRatingContexts.AsNoTracking()
            .Where(item => item.UserId == userId)
            .ToDictionaryAsync(item => item.TypeCode, cancellationToken);

        var recentRows = await db.Games.AsNoTracking()
            .Where(item => item.Status == GameStatus.Finished && (item.WhitePlayerId == userId || item.BlackPlayerId == userId))
            .OrderByDescending(item => item.FinishedAtUtc)
            .Take(15)
            .Select(item => new { item.Id, item.WhitePlayerId, item.BlackPlayerId, item.Result, item.ExpectedPly, item.FinishedAtUtc })
            .ToListAsync(cancellationToken);
        var opponentIds = recentRows
            .Select(item => item.WhitePlayerId == userId ? item.BlackPlayerId : item.WhitePlayerId)
            .Distinct()
            .ToArray();
        var opponents = await db.Users.AsNoTracking()
            .Where(item => opponentIds.Contains(item.Id))
            .ToDictionaryAsync(item => item.Id, item => item.DisplayName, cancellationToken);
        var recentIds = recentRows.Select(item => item.Id).ToArray();
        var ratingAfter = await db.RatingChanges.AsNoTracking()
            .Where(item => item.UserId == userId && recentIds.Contains(item.GameId))
            .ToDictionaryAsync(item => item.GameId, item => item.NewRating, cancellationToken);

        var completedGames = rhythmCounts.Sum(item => item.Count);
        var completedLessons = await db.LearningContentProgresses.AsNoTracking()
            .CountAsync(item => item.StudentUserId == userId, cancellationToken);
        var followers = await db.UserFriends.AsNoTracking().CountAsync(item => item.FriendUserId == userId, cancellationToken);
        var friendCount = await db.UserFriends.AsNoTracking()
            .Where(item => item.UserId == userId || item.FriendUserId == userId)
            .Select(item => item.UserId == userId ? item.FriendUserId : item.UserId)
            .Distinct()
            .CountAsync(cancellationToken);

        var tournamentRows = await (
            from participant in db.TournamentParticipants.AsNoTracking()
            join tournament in db.Tournaments.AsNoTracking() on participant.TournamentId equals tournament.Id
            where participant.UserId == userId
            orderby tournament.EndsAtUtc descending
            select new
            {
                tournament.Id,
                tournament.Name,
                tournament.Status,
                tournament.Type,
                tournament.GameMode,
                tournament.Variant,
                tournament.StartsAtUtc,
                tournament.EndsAtUtc,
                ParticipantStatus = participant.Status,
                participant.Score,
                participant.Rank
            })
            .Take(50)
            .ToListAsync(cancellationToken);
        var tournamentParticipations = new List<ProfileTournamentParticipationDto>();
        var trophies = new List<ProfileTournamentTrophyDto>();
        foreach (var tournament in tournamentRows)
        {
            TournamentStandingDto? standing = null;
            if (tournament.Status == TournamentStatus.Finished)
            {
                standing = (await tournaments.GetStandingsForAdministrationAsync(tournament.Id, cancellationToken))
                    .SingleOrDefault(item => item.UserId == userId);
            }

            var rank = standing?.Rank ?? (tournament.Rank > 0 ? tournament.Rank : null);
            var score = standing?.Score ?? tournament.Score;
            tournamentParticipations.Add(new ProfileTournamentParticipationDto(
                tournament.Id,
                tournament.Name,
                tournament.Status.ToString(),
                tournament.ParticipantStatus.ToString(),
                tournament.Type,
                tournament.GameMode,
                tournament.Variant,
                tournament.StartsAtUtc,
                tournament.EndsAtUtc,
                score,
                rank));
            if (tournament.Status == TournamentStatus.Finished && rank is >= 1 and <= 3)
                trophies.Add(new ProfileTournamentTrophyDto(tournament.Id, tournament.Name, rank.Value, score, tournament.EndsAtUtc));
        }

        var memberAcademies = await (
            from membership in db.AcademyMemberships.AsNoTracking()
            join academy in db.Academies.AsNoTracking() on membership.AcademyId equals academy.Id
            where membership.UserId == userId
                && membership.LeftAtUtc == null
                && !membership.IsTeacher
                && academy.OwnerUserId != userId
                && academy.IsActive
            select new { academy.Id, academy.Name, academy.LogoPath, membership.JoinedAtUtc })
            .ToListAsync(cancellationToken);
        var academyMemberships = memberAcademies
            .Select(item => new ProfileAcademyMembershipDto(
                item.Id,
                item.Name,
                ManagedAcademyLogoPath(item.Id, item.LogoPath),
                "Inscrito",
                item.JoinedAtUtc))
            .OrderByDescending(item => item.JoinedAtUtc)
            .ToArray();

        var courseEnrollmentRows = await (
            from enrollment in db.Enrollments.AsNoTracking()
            join offering in db.CourseOfferings.AsNoTracking() on enrollment.OfferingId equals offering.Id
            join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
            join academy in db.Academies.AsNoTracking() on enrollment.AcademyId equals academy.Id
            where enrollment.StudentUserId == userId
            orderby enrollment.CreatedAtUtc descending
            select new
            {
                EnrollmentId = enrollment.Id,
                AcademyId = academy.Id,
                AcademyName = academy.Name,
                CourseId = course.Id,
                CourseName = course.Name,
                OfferingId = offering.Id,
                OfferingName = offering.Name,
                enrollment.Status,
                offering.StartsAtUtc,
                offering.EndsAtUtc,
                EnrolledAtUtc = enrollment.CreatedAtUtc,
                enrollment.AvailableSessions
            })
            .Take(50)
            .ToArrayAsync(cancellationToken);
        var courseEnrollments = courseEnrollmentRows
            .Select(item => new ProfileCourseEnrollmentDto(
                item.EnrollmentId,
                item.AcademyId,
                item.AcademyName,
                item.CourseId,
                item.CourseName,
                item.OfferingId,
                item.OfferingName,
                item.Status.ToString(),
                item.StartsAtUtc,
                item.EndsAtUtc,
                item.EnrolledAtUtc,
                item.AvailableSessions))
            .ToArray();

        return new ProfileDashboardDto(
            user.DisplayName,
            user.UserName,
            user.Email,
            user.FirstName,
            user.LastName,
            user.CountryId,
            country?.Name,
            country?.FlagImagePath,
            user.DocumentType,
            user.DocumentNumber,
            user.PhoneNumber,
            avatarUrl,
            user.CreatedAtUtc,
            followers,
            friendCount,
            completedGames,
            completedLessons,
            rating,
            RatingPools.Select(pool => new ProfileRhythmActivityDto(pool.Key, pool.Name, countsByRhythm.GetValueOrDefault(pool.Key))).ToArray(),
            RatingPools.Select(pool =>
            {
                var hasRecord = ratingContexts.TryGetValue(pool.TypeCode, out var context);
                return new ProfileRatingPoolDto(pool.Key, pool.Name, context?.Rating ?? PlayerRating.InitialRating, context?.GamesPlayed ?? 0, hasRecord);
            }).ToArray(),
            recentRows.Select(item =>
            {
                var isWhite = item.WhitePlayerId == userId;
                var opponentId = isWhite ? item.BlackPlayerId : item.WhitePlayerId;
                return new ProfileRecentGameDto(
                    item.Id,
                    opponents.GetValueOrDefault(opponentId, "Oponente no disponible"),
                    ResultForPlayer(item.Result, isWhite),
                    ScoreForPlayer(item.Result, isWhite),
                    item.ExpectedPly,
                    item.FinishedAtUtc ?? user.CreatedAtUtc,
                    ratingAfter.GetValueOrDefault(item.Id));
            }).ToArray(),
            trophies,
            tournamentParticipations,
            academyMemberships,
            courseEnrollments);
    }

    private static string ClassifyRhythm(string timeControl)
    {
        var parts = timeControl.Split('+', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out var minutes) || !int.TryParse(parts[1], out var increment)) return "classical";
        var estimatedSeconds = minutes * 60 + increment * 40;
        return estimatedSeconds < 180 ? "bullet" : estimatedSeconds < 600 ? "blitz" : estimatedSeconds < 3600 ? "rapid" : "classical";
    }

    private static string? ManagedAvatarPath(Guid userId, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var prefix = $"/uploads/avatars/{userId:N}/";
        if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return null;

        var fileName = value[prefix.Length..];
        if (fileName is "avatar.png" or "avatar.jpg" or "avatar.webp") return value;

        const string generatedPrefix = "avatar-";
        var extension = Path.GetExtension(fileName);
        if (!fileName.StartsWith(generatedPrefix, StringComparison.OrdinalIgnoreCase)
            || extension is not ".png" and not ".jpg" and not ".webp") return null;

        var identifier = fileName[generatedPrefix.Length..^extension.Length];
        return Guid.TryParseExact(identifier, "N", out _) ? value : null;
    }

    private static string? ManagedAcademyLogoPath(Guid academyId, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var prefix = $"/uploads/academies/{academyId:N}/";
        if (!value.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var fileName = value[prefix.Length..];
        if (fileName.Length == 0 || fileName.IndexOfAny(['/', '\\']) >= 0) return null;
        var extension = Path.GetExtension(fileName);
        if (extension is not ".png" and not ".jpg" and not ".jpeg" and not ".webp") return null;
        var stem = fileName[..^extension.Length];
        return string.Equals(stem, "logo", StringComparison.Ordinal)
               || stem.StartsWith("logo-", StringComparison.Ordinal) && Guid.TryParseExact(stem[5..], "N", out _)
            ? value
            : null;
    }

    private static string ResultForPlayer(string? result, bool isWhite) => result switch
    {
        "1-0" when isWhite => "Victoria",
        "0-1" when !isWhite => "Victoria",
        "1/2-1/2" => "Empate",
        "1-0" or "0-1" => "Derrota",
        _ => "Sin resultado"
    };

    private static string ScoreForPlayer(string? result, bool isWhite) => result switch
    {
        "1/2-1/2" => "½ - ½",
        "1-0" => isWhite ? "1 - 0" : "0 - 1",
        "0-1" => isWhite ? "0 - 1" : "1 - 0",
        _ => "—"
    };
}
