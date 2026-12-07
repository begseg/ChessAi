using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Common;
using Chess.Domain.Backoffice;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class PublicAcademyCatalogService(ChessDbContext db, IClock clock) : IPublicAcademyCatalogService
{
    public async Task<IReadOnlyCollection<PublicAcademyDto>> ListActiveAcademiesAsync(string? search, Guid? actorUserId, CancellationToken ct)
    {
        var term = (search ?? string.Empty).Trim();
        var academies = db.Academies.AsNoTracking().Where(academy => academy.IsActive);
        if (actorUserId is Guid actor)
        {
            academies = academies.Where(academy =>
                academy.OwnerUserId != actor
                && !db.AcademyMemberships.Any(membership => membership.AcademyId == academy.Id && membership.UserId == actor && membership.LeftAtUtc == null)
                && !db.Enrollments.Any(enrollment => enrollment.AcademyId == academy.Id && enrollment.StudentUserId == actor && enrollment.Status == EnrollmentStatus.Active));
        }
        if (term.Length > 0) academies = academies.Where(academy => academy.Name.Contains(term));
        return await academies
            .OrderBy(academy => academy.Name)
            .ThenBy(academy => academy.Id)
            .Select(academy => new PublicAcademyDto(academy.Id, academy.Name, academy.Description, academy.PublicLogoPath, academy.PublicBannerPath, 0, 0, academy.WebsiteUrl))
            .ToArrayAsync(ct);
    }

    public async Task<PublicAcademyDirectoryPageDto> SearchActiveAcademiesAsync(string? search, string? course, bool onlyWithSeats, string? sort, int page, int pageSize, Guid? actorUserId, CancellationToken ct)
    {
        var normalizedPage = Math.Max(page, 1);
        var normalizedPageSize = Math.Clamp(pageSize, 1, 24);
        var term = (search ?? string.Empty).Trim();
        var courseTerm = (course ?? string.Empty).Trim();
        var now = clock.UtcNow;
        var academies = db.Academies.AsNoTracking().Where(academy => academy.IsActive);
        if (actorUserId is Guid actor)
        {
            academies = academies.Where(academy =>
                academy.OwnerUserId != actor
                && !db.AcademyMemberships.Any(membership => membership.AcademyId == academy.Id && membership.UserId == actor && membership.LeftAtUtc == null)
                && !db.Enrollments.Any(enrollment => enrollment.AcademyId == academy.Id && enrollment.StudentUserId == actor && enrollment.Status == EnrollmentStatus.Active));
        }
        if (term.Length > 0) academies = academies.Where(academy => academy.Name.Contains(term) || academy.Description.Contains(term));
        if (courseTerm.Length > 0) academies = academies.Where(academy => db.AcademyCourses.Any(item => item.AcademyId == academy.Id && item.IsActive && (item.Name.Contains(courseTerm) || item.Description.Contains(courseTerm))));
        if (onlyWithSeats) academies = academies.Where(academy => db.CourseOfferings.Any(offering => offering.AcademyId == academy.Id && offering.Status == OfferingStatus.Open && offering.IsPublic && offering.EndsAtUtc >= now && (offering.Capacity == 0 || db.Enrollments.Count(enrollment => enrollment.OfferingId == offering.Id && (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Pending || enrollment.Status == EnrollmentStatus.Suspended)) < offering.Capacity)));
        var totalCount = await academies.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)normalizedPageSize));
        normalizedPage = Math.Min(normalizedPage, totalPages);
        var ordered = string.Equals(sort, "offers", StringComparison.OrdinalIgnoreCase)
            ? academies.OrderByDescending(academy => db.CourseOfferings.Count(offering => offering.AcademyId == academy.Id && offering.Status == OfferingStatus.Open && offering.IsPublic && offering.EndsAtUtc >= now)).ThenBy(academy => academy.Name).ThenBy(academy => academy.Id)
            : academies.OrderBy(academy => academy.Name).ThenBy(academy => academy.Id);
        var items = await ordered
            .Skip((normalizedPage - 1) * normalizedPageSize).Take(normalizedPageSize)
            .Select(academy => new PublicAcademyDto(academy.Id, academy.Name, academy.Description, academy.PublicLogoPath, academy.PublicBannerPath,
                db.CourseOfferings.Count(offering => offering.AcademyId == academy.Id && offering.Status == OfferingStatus.Open && offering.IsPublic && offering.EndsAtUtc >= now),
                db.CourseOfferings.Where(offering => offering.AcademyId == academy.Id && offering.Status == OfferingStatus.Open && offering.IsPublic && offering.EndsAtUtc >= now && offering.Capacity > 0).Sum(offering => (int?)(offering.Capacity - db.Enrollments.Count(enrollment => enrollment.OfferingId == offering.Id && (enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Pending || enrollment.Status == EnrollmentStatus.Suspended)))) ?? 0,
                academy.WebsiteUrl))
            .ToArrayAsync(ct);
        return new PublicAcademyDirectoryPageDto(items, normalizedPage, normalizedPageSize, totalCount, totalPages);
    }

    public async Task<PublicAcademyDetailDto?> GetActiveAcademyAsync(Guid academyId, CancellationToken ct)
    {
        var academy = await db.Academies.AsNoTracking()
            .Where(item => item.Id == academyId && item.IsActive)
            .Select(item => new PublicAcademyDto(item.Id, item.Name, item.Description, item.PublicLogoPath, item.PublicBannerPath, 0, 0, item.WebsiteUrl))
            .SingleOrDefaultAsync(ct);
        if (academy is null) return null;

        var courses = await db.AcademyCourses.AsNoTracking()
            .Where(course => course.AcademyId == academyId && course.IsActive)
            .OrderBy(course => course.Name)
            .Select(course => new PublicAcademyCourseDto(
                course.Id,
                course.Code,
                course.Name,
                course.Description,
                db.CourseOfferings.Where(offering => offering.CourseId == course.Id && offering.Status == OfferingStatus.Open)
                    .OrderBy(offering => offering.Name)
                    .Select(offering => offering.Name)
                    .ToArray()))
            .ToArrayAsync(ct);
        var now = clock.UtcNow;
        var offerings = await (from offering in db.CourseOfferings.AsNoTracking()
                               join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
                               join enrollment in db.Enrollments.AsNoTracking() on offering.Id equals enrollment.OfferingId into enrollments
                               where offering.AcademyId == academyId
                                     && course.IsActive
                                     && offering.Status == OfferingStatus.Open
                                     && offering.IsPublic
                                     && offering.EndsAtUtc >= now
                               orderby offering.StartsAtUtc, course.Name, offering.Name
                               select new PublicAcademyOfferingDto(
                                   academy.AcademyId, academy.Name, academy.Description, academy.LogoPath, academy.BannerPath,
                                   course.Id, course.Code, course.Name, course.Description,
                                   offering.Id, offering.Name, offering.Description, offering.StartsAtUtc, offering.EndsAtUtc,
                                   offering.Amount, offering.SessionCount, offering.Capacity, enrollments.Count(enrollment => enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Pending || enrollment.Status == EnrollmentStatus.Suspended), offering.Schedule,
                                   db.Users.Where(user => user.Id == offering.TeacherUserId && user.IsActive).Select(user => user.DisplayName).FirstOrDefault(), offering.PaymentMode.ToString(), offering.PaymentFrequency, offering.PaymentFrequencyUnit.HasValue ? offering.PaymentFrequencyUnit.Value.ToString() : null))
            .ToArrayAsync(ct);
        var tournaments = await (from assignment in db.AcademyTournamentAssignments.AsNoTracking()
                                 join tournament in db.Tournaments.AsNoTracking() on assignment.TournamentId equals tournament.Id
                                 join participant in db.TournamentParticipants.AsNoTracking() on tournament.Id equals participant.TournamentId into participants
                                 where assignment.AcademyId == academyId && tournament.Visibility == "Public" && tournament.Status != Chess.Domain.Backoffice.TournamentStatus.Cancelled && tournament.EndsAtUtc >= now
                                 orderby tournament.StartsAtUtc, tournament.Name
                                 select new PublicAcademyTournamentDto(tournament.Id, tournament.Code, tournament.Name, tournament.Type, tournament.GameMode, tournament.Variant, tournament.InitialSeconds, tournament.IncrementSeconds, tournament.Rounds, tournament.MaximumPlayers, participants.Count(item => item.Status == PublicationStatus.Active), tournament.Status.ToString(), tournament.StartsAtUtc, tournament.EndsAtUtc)).ToArrayAsync(ct);
        // El contacto administrativo de ChessFace es interno y no se expone en el
        // detalle público de una academia.
        return new PublicAcademyDetailDto(academy, courses, offerings, tournaments);
    }

    public async Task<IReadOnlyCollection<PublicAcademyOfferingDto>> ListOpenOfferingsAsync(string? search, CancellationToken ct)
    {
        var term = (search ?? string.Empty).Trim();
        var now = clock.UtcNow;
        var query = from offering in db.CourseOfferings.AsNoTracking()
                    join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
                    join academy in db.Academies.AsNoTracking() on offering.AcademyId equals academy.Id
                    join enrollment in db.Enrollments.AsNoTracking() on offering.Id equals enrollment.OfferingId into enrollments
                    where academy.IsActive && course.IsActive && offering.Status == OfferingStatus.Open && offering.IsPublic && offering.EndsAtUtc >= now
                    select new { offering, course, academy, EnrolledCount = enrollments.Count(enrollment => enrollment.Status == EnrollmentStatus.Active || enrollment.Status == EnrollmentStatus.Pending || enrollment.Status == EnrollmentStatus.Suspended) };
        if (term.Length > 0)
        {
            query = query.Where(x => x.academy.Name.Contains(term) || x.course.Name.Contains(term) || x.offering.Name.Contains(term));
        }
        var offerings = await query.OrderBy(x => x.offering.StartsAtUtc).ThenBy(x => x.academy.Name).ToListAsync(ct);
        return offerings.Select(x => new PublicAcademyOfferingDto(
            x.academy.Id, x.academy.Name, x.academy.Description, x.academy.PublicLogoPath, x.academy.PublicBannerPath,
            x.course.Id, x.course.Code, x.course.Name, x.course.Description,
            x.offering.Id, x.offering.Name, x.offering.Description, x.offering.StartsAtUtc, x.offering.EndsAtUtc,
            x.offering.Amount, x.offering.SessionCount, x.offering.Capacity, x.EnrolledCount, x.offering.Schedule,
            db.Users.Where(user => user.Id == x.offering.TeacherUserId && user.IsActive).Select(user => user.DisplayName).FirstOrDefault(), x.offering.PaymentMode.ToString(), x.offering.PaymentFrequency, x.offering.PaymentFrequencyUnit.HasValue ? x.offering.PaymentFrequencyUnit.Value.ToString() : null)).ToArray();
    }

    public async Task<PublicAcademyOfferingDto?> GetOpenOfferingAsync(Guid offeringId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        return await (from offering in db.CourseOfferings.AsNoTracking()
                      join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
                      join academy in db.Academies.AsNoTracking() on offering.AcademyId equals academy.Id
                      join enrollment in db.Enrollments.AsNoTracking() on offering.Id equals enrollment.OfferingId into enrollments
                      where offering.Id == offeringId && academy.IsActive && course.IsActive
                            && offering.Status == OfferingStatus.Open && offering.IsPublic && offering.EndsAtUtc >= now
                      select new PublicAcademyOfferingDto(
                          academy.Id, academy.Name, academy.Description, academy.PublicLogoPath, academy.PublicBannerPath,
                          course.Id, course.Code, course.Name, course.Description,
                          offering.Id, offering.Name, offering.Description, offering.StartsAtUtc, offering.EndsAtUtc,
                          offering.Amount, offering.SessionCount, offering.Capacity,
                          enrollments.Count(item => item.Status == EnrollmentStatus.Active || item.Status == EnrollmentStatus.Pending || item.Status == EnrollmentStatus.Suspended),
                          offering.Schedule,
                          db.Users.Where(user => user.Id == offering.TeacherUserId && user.IsActive).Select(user => user.DisplayName).FirstOrDefault(),
                          offering.PaymentMode.ToString(), offering.PaymentFrequency, offering.PaymentFrequencyUnit.HasValue ? offering.PaymentFrequencyUnit.Value.ToString() : null))
            .SingleOrDefaultAsync(ct);
    }

}
