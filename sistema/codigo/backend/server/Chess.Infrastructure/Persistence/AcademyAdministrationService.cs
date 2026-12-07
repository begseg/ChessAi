using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Academy;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Chess.Infrastructure.Integrations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Data;
using System.Security.Cryptography;

namespace Chess.Infrastructure.Persistence;

internal sealed class AcademyAdministrationService(ChessDbContext db, IClock clock, IOptions<JitsiOptions> jitsi, IFieldProtector fieldProtector, Chess.Application.Games.IChessRulesEngine rulesEngine, IClassroomRealtimePublisher realtime, ClassroomMessageModerationPolicy messageModeration, ClassroomAttendancePolicy attendancePolicy, IAcademyScopeAccessService academyAccess) : IAcademyAdministrationService
{
    private static readonly DateTimeOffset FreeOfferingEndUtc = new(9999, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public async Task<IReadOnlyCollection<AcademyTournamentDto>> ListAcademyTournamentsAsync(Guid academyId, Guid actor, CancellationToken ct)
    {
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actor, Chess.Application.Authorization.BackofficeResource.Tournament, Chess.Application.Authorization.BackofficeAction.Read, ct);
        // EF cannot translate member access through the AcademyTournamentRow record
        // when it is used by OrderBy after the correlated-count projection. Materialize
        // the academy-scoped rows first, then order the small administrative result set.
        var rows = await AcademyTournamentQuery(academyId).ToArrayAsync(ct);
        return rows.OrderByDescending(x => x.Tournament.StartsAtUtc).Select(MapTournament).ToArray();
    }

    public async Task<AcademyTournamentConfigurationDto> GetAcademyTournamentConfigurationAsync(Guid academyId, Guid actor, CancellationToken ct)
    {
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actor, Chess.Application.Authorization.BackofficeResource.Tournament, Chess.Application.Authorization.BackofficeAction.Read, ct);
        var variants = await db.GameVariantCatalogs.AsNoTracking()
            .Where(item => item.Status == PublicationStatus.Active)
            .OrderBy(item => item.Name)
            .Select(item => new TournamentVariantOptionDto(item.Code, item.Name, item.Code == "handicap"))
            .ToArrayAsync(ct);
        var controls = await db.GameTimeControls.AsNoTracking()
            .Where(item => item.Status == PublicationStatus.Active)
            .OrderBy(item => item.InitialMinutes)
            .ThenBy(item => item.IncrementSeconds)
            .ToArrayAsync(ct);
        var modes = await db.GameModes.AsNoTracking()
            .Where(item => item.Status == PublicationStatus.Active)
            .OrderBy(item => item.Name)
            .ToArrayAsync(ct);
        return new AcademyTournamentConfigurationDto(
            variants,
            modes.Select(mode => new TournamentModeOptionDto(
                mode.Id,
                mode.Code,
                mode.Name,
                controls.Where(control => control.ModeId == mode.Id)
                    .Select(control => new TournamentTimeControlOptionDto(control.Id, $"{control.InitialMinutes} + {control.IncrementSeconds}", control.InitialMinutes, control.IncrementSeconds))
                    .ToArray()))
                .Where(mode => mode.TimeControls.Count > 0)
                .ToArray());
    }

    public async Task<AcademyTournamentDto> CreateAcademyTournamentAsync(Guid academyId, CreateAcademyTournamentRequest request, Guid actor, CancellationToken ct)
    {
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actor, Chess.Application.Authorization.BackofficeResource.Tournament, Chess.Application.Authorization.BackofficeAction.Create, ct);
        if (!await db.Academies.AsNoTracking().AnyAsync(x => x.Id == academyId, ct)) throw new DomainException("academy.not_found", "Academy was not found.");
        var variant = Chess.Domain.Games.GameVariants.NormalizeSupported(request.Variant);
        var gameMode = ManagedEntity.Required(request.GameMode, 40).ToLowerInvariant();
        var initialFen = string.Equals(variant, "handicap", StringComparison.Ordinal) && !string.IsNullOrWhiteSpace(request.InitialFen)
            ? request.InitialFen.Trim()
            : null;
        await EnsureActiveTournamentConfigurationAsync(gameMode, variant, request.InitialSeconds, request.IncrementSeconds, initialFen, ct);
        var code = await GenerateTournamentCodeAsync(ct);
        var tournament = Tournament.Create(code, request.Name, request.StartsAtUtc, request.EndsAtUtc, request.Type, gameMode, variant, request.InitialSeconds, request.IncrementSeconds, request.Rounds, request.MinimumRating, request.MaximumRating, request.MinimumPlayers, request.MaximumPlayers, request.Visibility, initialFen, request.MinimumGames, request.MinimumStreak, request.StreakIncrement, request.MaximumStreak);
        db.Tournaments.Add(tournament);
        db.AcademyTournamentAssignments.Add(AcademyTournamentAssignment.Create(academyId, tournament.Id, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        return MapTournament(new AcademyTournamentRow(tournament, 0, 0, 0, academyId));
    }

    private async Task<string> GenerateTournamentCodeAsync(CancellationToken ct)
    {
        for (var attempt = 0; attempt < 32; attempt++)
        {
            var candidate = RandomNumberGenerator.GetInt32(1, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
            if (!await db.Tournaments.AsNoTracking().AnyAsync(item => item.Code == candidate, ct)) return candidate;
        }
        throw new DomainException("tournament.code_generation_failed", "A unique tournament code could not be generated.");
    }

    private async Task EnsureActiveTournamentConfigurationAsync(string gameMode, string variant, int initialSeconds, int incrementSeconds, string? initialFen, CancellationToken ct)
    {
        if (!await db.GameVariantCatalogs.AsNoTracking().AnyAsync(item => item.Code == variant && item.Status == PublicationStatus.Active, ct))
            throw new DomainException("tournament.variant_inactive", "The selected tournament variant is not active.");

        var mode = await db.GameModes.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Code == gameMode && item.Status == PublicationStatus.Active, ct);
        if (mode is null)
            throw new DomainException("tournament.game_mode_inactive", "The selected tournament game mode is not active.");

        if (initialSeconds < 60 || initialSeconds % 60 != 0 || incrementSeconds < 0)
            throw new DomainException("tournament.time_control_inactive", "The selected tournament time control is not active.");

        var initialMinutes = initialSeconds / 60;
        if (!await db.GameTimeControls.AsNoTracking().AnyAsync(item =>
                item.ModeId == mode.Id &&
                item.InitialMinutes == initialMinutes &&
                item.IncrementSeconds == incrementSeconds &&
                item.Status == PublicationStatus.Active, ct))
            throw new DomainException("tournament.time_control_inactive", "The selected tournament time control is not active for its game mode.");

        if (!string.IsNullOrWhiteSpace(initialFen) && !rulesEngine.IsValidFen(initialFen))
            throw new DomainException("tournament.initial_fen_invalid", "The configured initial FEN is invalid.");
    }

    public async Task<AcademyTournamentDetailDto> GetAcademyTournamentAsync(Guid academyId, Guid tournamentId, Guid actor, CancellationToken ct)
    {
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actor, Chess.Application.Authorization.BackofficeResource.Tournament, Chess.Application.Authorization.BackofficeAction.Read, ct);
        var row = await AcademyTournamentQuery(academyId, tournamentId).SingleOrDefaultAsync(ct)
            ?? throw new DomainException("tournament.not_found", "Tournament was not found.");
        var participantRows = await (from participant in db.TournamentParticipants.AsNoTracking()
                                     join user in db.Users.AsNoTracking() on participant.UserId equals user.Id
                                     where participant.TournamentId == tournamentId && participant.Status == PublicationStatus.Active
                                     orderby participant.Score descending, user.DisplayName
                                     select new { participant, user.DisplayName }).ToArrayAsync(ct);
        var standings = participantRows.Select((x, index) => new TournamentStandingDto(index + 1, x.participant.UserId, x.DisplayName, x.participant.Score, 0, x.participant.Wins, x.participant.Draws, x.participant.Losses, 0)).ToArray();
        var rounds = await db.TournamentRounds.AsNoTracking().Where(x => x.TournamentId == tournamentId).OrderBy(x => x.Number).ToArrayAsync(ct);
        var pairings = await db.TournamentPairings.AsNoTracking().Where(x => x.TournamentId == tournamentId).OrderBy(x => x.CreatedAtUtc).ToArrayAsync(ct);
        var participantIds = pairings.Select(pairing => pairing.WhiteUserId)
            .Concat(pairings.Where(pairing => pairing.BlackUserId is Guid).Select(pairing => pairing.BlackUserId!.Value))
            .Distinct()
            .ToArray();
        var names = await db.Users.AsNoTracking().Where(user => participantIds.Contains(user.Id)).ToDictionaryAsync(user => user.Id, user => user.DisplayName, ct);
        var roundDtos = rounds.Select(round => new TournamentRoundDto(round.Id, round.Number, round.Status.ToString(), pairings.Where(pairing => pairing.TournamentRoundId == round.Id).Select(pairing => new TournamentPairingDto(pairing.Id, pairing.WhiteUserId, names.GetValueOrDefault(pairing.WhiteUserId, "Jugador"), pairing.BlackUserId, pairing.BlackUserId is Guid black ? names.GetValueOrDefault(black, "Jugador") : null, pairing.GameId, pairing.Result, pairing.WhiteScore, pairing.BlackScore, pairing.IsCompleted)).ToArray())).ToArray();
        return new AcademyTournamentDetailDto(MapTournament(row), standings, roundDtos);
    }

    public async Task EnsureCanOperateAcademyTournamentAsync(Guid academyId, Guid tournamentId, Guid actor, CancellationToken ct)
    {
        await academyAccess.EnsureCanPerformAcademyActionAsync(academyId, actor, Chess.Application.Authorization.BackofficeResource.Tournament, Chess.Application.Authorization.BackofficeAction.Operate, ct);
        var belongsToAcademy = await db.AcademyTournamentAssignments.AsNoTracking()
            .AnyAsync(item => item.AcademyId == academyId && item.TournamentId == tournamentId, ct);
        if (!belongsToAcademy)
            throw new DomainException("tournament.not_found", "Tournament was not found.");
    }

    public async Task<IReadOnlyCollection<CountryDto>> ListCountriesAsync(CancellationToken ct) =>
        (await db.ReferenceCountries.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync(ct)).Select(x => new CountryDto(x.Id, x.Code, x.Name, x.PublicFlagImagePath)).ToArray();

    public async Task<IReadOnlyCollection<AdminCountryDto>> ListAdminCountriesAsync(CancellationToken ct)
    {
        var countries = await db.ReferenceCountries.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct);
        var usage = await db.Academies.AsNoTracking().Where(x => x.CountryId.HasValue)
            .GroupBy(x => x.CountryId!.Value).Select(x => new { CountryId = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.CountryId, x => x.Count, ct);
        return countries.Select(country => AdminCountry(country, usage.GetValueOrDefault(country.Id))).ToArray();
    }

    public async Task<AdminCountryDto> GetAdminCountryAsync(Guid countryId, CancellationToken ct)
    {
        var country = await db.ReferenceCountries.AsNoTracking().SingleOrDefaultAsync(x => x.Id == countryId, ct)
            ?? throw new DomainException("country.not_found", "Country was not found.");
        var usage = await db.Academies.AsNoTracking().CountAsync(x => x.CountryId == countryId, ct);
        return AdminCountry(country, usage);
    }

    public async Task<AdminCountryDto> CreateCountryAsync(SaveCountryRequest request, CancellationToken ct)
    {
        var country = ReferenceCountry.Create(request.Code, request.Name);
        country.SetActive(request.IsActive);
        db.ReferenceCountries.Add(country);
        await db.SaveChangesAsync(ct);
        return AdminCountry(country, 0);
    }

    public async Task<AdminCountryDto> UpdateCountryAsync(Guid countryId, SaveCountryRequest request, CancellationToken ct)
    {
        var country = await db.ReferenceCountries.SingleOrDefaultAsync(x => x.Id == countryId, ct)
            ?? throw new DomainException("country.not_found", "Country was not found.");
        if (!string.Equals(country.Code, request.Code?.Trim(), StringComparison.Ordinal))
            throw new DomainException("country.code_immutable", "Country code cannot be changed after creation.");
        country.Update(request.Name, country.FlagImagePath);
        country.SetActive(request.IsActive);
        await db.SaveChangesAsync(ct);
        return await GetAdminCountryAsync(countryId, ct);
    }

    public async Task<AdminCountryDto> UpdateCountryFlagAsync(Guid countryId, string? flagImagePath, CancellationToken ct)
    {
        var country = await db.ReferenceCountries.SingleOrDefaultAsync(x => x.Id == countryId, ct)
            ?? throw new DomainException("country.not_found", "Country was not found.");
        if (!string.IsNullOrWhiteSpace(flagImagePath) && !IsManagedCountryFlagPath(countryId, flagImagePath))
            throw new DomainException("country.invalid_flag_path", "Country flag must use local managed storage.");
        country.Update(country.Name, flagImagePath);
        await db.SaveChangesAsync(ct);
        return await GetAdminCountryAsync(countryId, ct);
    }

    private static bool IsManagedCountryFlagPath(Guid countryId, string path)
    {
        var prefix = $"/uploads/countries/{countryId:D}/flag.";
        return path.StartsWith(prefix, StringComparison.Ordinal) && path[prefix.Length..] is "png" or "jpg" or "jpeg" or "webp";
    }

    private static AdminCountryDto AdminCountry(ReferenceCountry country, int academyUsageCount) =>
        new(country.Id, country.Code, country.Name, country.PublicFlagImagePath, country.IsActive, academyUsageCount);

    public async Task<IReadOnlyCollection<AcademyDto>> ListAcademiesAsync(Guid actor, CancellationToken ct)
    {
        var isAdministrator = await academyAccess.IsAdministratorAsync(actor, ct);
        var academies = await db.Academies.AsNoTracking()
            .Where(x => isAdministrator || x.OwnerUserId == actor)
            .OrderBy(x => x.Name)
            .ToListAsync(ct);
        return await MapAcademyListAsync(academies, ct);
    }

    public async Task<IReadOnlyCollection<AcademyDto>> ListMyAcademiesAsync(Guid actor, CancellationToken ct)
    {
        var academies = await db.Academies.AsNoTracking()
            .Where(x => x.OwnerUserId == actor)
            .OrderBy(x => x.Name)
            .ToListAsync(ct);
        return await MapAcademyListAsync(academies, ct);
    }

    private async Task<IReadOnlyCollection<AcademyDto>> MapAcademyListAsync(IReadOnlyCollection<Academy> academies, CancellationToken ct)
    {
        var ownerIds = academies.Select(item => item.OwnerUserId).Distinct().ToArray();
        var owners = await db.Users.AsNoTracking()
            .Where(item => ownerIds.Contains(item.Id))
            .Select(item => new AcademyOwnerDto(item.Id, item.DisplayName, item.UserName))
            .ToDictionaryAsync(item => item.Id, ct);
        return academies
            .Select(item => Map(item, owners.GetValueOrDefault(item.OwnerUserId)))
            .ToArray();
    }

    public Task<AcademyDto> CreateAcademyAsync(CreateAcademyRequest request, Guid actor, CancellationToken ct) =>
        CreateAcademyCoreAsync(request, actor, false, ct);

    public Task<AcademyDto> CreateMyAcademyAsync(CreateAcademyRequest request, Guid actor, CancellationToken ct) =>
        CreateAcademyCoreAsync(request, actor, true, ct);

    private async Task<AcademyDto> CreateAcademyCoreAsync(CreateAcademyRequest request, Guid actor, bool grantOwnerRole, CancellationToken ct)
    {
        await EnsureCountryAsync(request.CountryId, ct);
        UserAccount? owner = null;
        if (grantOwnerRole)
        {
            owner = await db.Users.Include(item => item.Roles).SingleOrDefaultAsync(item => item.Id == actor, ct)
                ?? throw new DomainException("identity.user_not_found", "User was not found.");
        }
        var code = string.IsNullOrWhiteSpace(request.Code) ? await NextAcademyCodeAsync(ct) : request.Code;
        var academy = Academy.Create(code, request.Name, request.Description, actor, request.CountryId, request.WebsiteUrl, request.MobilePhone, request.ContactEmail, request.ContactPhone, clock.UtcNow);
        db.Academies.Add(academy);
        db.AcademyContacts.Add(AcademyContact.Create(academy.Id, request.ContactFirstName, request.ContactLastName, request.ContactMobilePhone, request.ContactPersonEmail));
        db.AcademyPaymentProfiles.Add(AcademyPaymentProfile.Create(academy.Id, Protect(request.AccountHolder), Protect(request.AccountNumber), Protect(request.InterbankCode), Protect(request.BinanceWallet)));
        // The aggregate collection is intentionally read-only to consumers. Adding the
        // assignment through the set makes its Added state explicit, instead of making
        // EF infer an update for a role assignment that has just been created.
        if (owner is not null && !owner.Roles.Any(item => item.Role == SystemRole.AcademyOwner))
            db.UserRoles.Add(UserRoleAssignment.Create(owner.Id, SystemRole.AcademyOwner, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        var ownerDto = owner is null
            ? await db.Users.AsNoTracking().Where(item => item.Id == actor)
                .Select(item => new AcademyOwnerDto(item.Id, item.DisplayName, item.UserName))
                .SingleOrDefaultAsync(ct)
            : new AcademyOwnerDto(owner.Id, owner.DisplayName, owner.UserName);
        return Map(academy, ownerDto);
    }

    public async Task<AcademyDetailDto> GetAcademyAsync(Guid academyId, Guid actor, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        return await DetailAsync(academy, ct);
    }

    public async Task<AcademyDetailDto> UpdateAcademyAsync(Guid academyId, UpdateAcademyRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCountryAsync(request.CountryId, ct);
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        if (!request.ExpectedRevision.HasValue || request.ExpectedRevision.Value < 0) throw new DomainException("academy.version_required", "The academy version is required to save an edit.");
        db.Entry(academy).Property(x => x.Revision).OriginalValue = request.ExpectedRevision.Value;
        academy.Update(request.Name, request.Description, request.CountryId, request.WebsiteUrl, request.MobilePhone, request.ContactEmail, request.ContactPhone, clock.UtcNow);
        var contact = await db.AcademyContacts.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.IsPrimary, ct);
        if (contact is null) db.AcademyContacts.Add(AcademyContact.Create(academyId, request.ContactFirstName, request.ContactLastName, request.ContactMobilePhone, request.ContactPersonEmail));
        else contact.Update(request.ContactFirstName, request.ContactLastName, request.ContactMobilePhone, request.ContactPersonEmail);
        var payment = await db.AcademyPaymentProfiles.SingleOrDefaultAsync(x => x.AcademyId == academyId, ct);
        if (payment is null) db.AcademyPaymentProfiles.Add(AcademyPaymentProfile.Create(academyId, Protect(request.AccountHolder), Protect(request.AccountNumber), Protect(request.InterbankCode), Protect(request.BinanceWallet)));
        else payment.Update(Protect(request.AccountHolder), Protect(request.AccountNumber), Protect(request.InterbankCode), Protect(request.BinanceWallet));
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("academy.concurrent_update", "The academy profile changed while it was being saved."); }
        return await DetailAsync(academy, ct);
    }

    public async Task<AcademyDetailDto> UpdateAcademyPublicationAsync(Guid academyId, UpdateAcademyPublicationRequest request, Guid actor, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        if (request.ExpectedRevision < 1) throw new DomainException("academy.version_required", "The academy version is required to change publication.");
        db.Entry(academy).Property(x => x.Revision).OriginalValue = request.ExpectedRevision;
        academy.SetActive(request.IsActive, clock.UtcNow);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new DomainException("academy.concurrent_update", "The academy profile changed while its publication was being updated."); }
        return await DetailAsync(academy, ct);
    }

    public async Task UpdateMediaAsync(Guid academyId, Guid actor, string? logoPath, string? bannerPath, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        academy.SetMedia(logoPath, bannerPath, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveMediaAsync(Guid academyId, Guid actor, bool logo, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        academy.ClearMedia(logo, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyCollection<CourseDto>> ListCoursesAsync(Guid academyId, Guid actor, CancellationToken ct)
    { await EnsureOwnerAsync(academyId, actor, ct); return (await db.AcademyCourses.AsNoTracking().Where(x => x.AcademyId == academyId).OrderBy(x => x.Name).ToListAsync(ct)).Select(Map).ToArray(); }
    public async Task<CourseDto> CreateCourseAsync(Guid academyId, CreateCourseRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var course = AcademyCourse.Create(academyId, await NextCourseCodeAsync(academyId, ct), request.Name, request.Description, clock.UtcNow);
        var module = CourseModule.CreateInitialBoard(course.Id, clock.UtcNow);
        var category = CourseCategory.CreateInitialBoard(module.Id);
        var activity = CourseActivity.CreateInitialBoard(category.Id);
        db.AcademyCourses.Add(course);
        db.CourseModules.Add(module);
        db.CourseCategories.Add(category);
        db.CourseActivities.Add(activity);
        db.CourseSheets.Add(CourseSheet.CreateInitialBoard(activity.Id));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(course);
    }
    public async Task<CourseDto> UpdateCourseAsync(Guid academyId, Guid courseId, UpdateCourseRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        var course = await db.AcademyCourses.SingleOrDefaultAsync(x => x.Id == courseId && x.AcademyId == academyId, ct) ?? throw new DomainException("course.not_found", "Course was not found.");
        if (!string.Equals(course.Code, request.Code?.Trim(), StringComparison.Ordinal)) throw new DomainException("course.code_immutable", "Course code cannot be changed after creation.");
        course.Update(course.Code, request.Name, request.Description);
        await db.SaveChangesAsync(ct);
        return Map(course);
    }
    public async Task<CourseDto> UpdateCoursePublicationAsync(Guid academyId, Guid courseId, UpdateCoursePublicationRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        var course = await db.AcademyCourses.SingleOrDefaultAsync(x => x.Id == courseId && x.AcademyId == academyId, ct) ?? throw new DomainException("course.not_found", "Course was not found.");
        course.SetActive(request.IsActive);
        await db.SaveChangesAsync(ct);
        return Map(course);
    }
    public async Task<IReadOnlyCollection<CourseModuleDto>> ListCourseModulesAsync(Guid academyId, Guid courseId, Guid actor, CancellationToken ct)
    { await EnsureCourseAsync(academyId, courseId, actor, ct); return (await db.CourseModules.AsNoTracking().Where(x => x.CourseId == courseId).OrderBy(x => x.SortOrder).ToListAsync(ct)).Select(x => new CourseModuleDto(x.Id, x.CourseId, x.Name, x.CategoryName, x.ActivityName, x.SortOrder, x.IsVisible)).ToArray(); }
    public async Task<IReadOnlyCollection<CourseContentModuleDto>> GetCourseContentAsync(Guid academyId, Guid courseId, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        var modules = await db.CourseModules.AsNoTracking().Where(x => x.CourseId == courseId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var moduleIds = modules.Select(x => x.Id).ToArray(); var categories = await db.CourseCategories.AsNoTracking().Where(x => moduleIds.Contains(x.ModuleId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var categoryIds = categories.Select(x => x.Id).ToArray(); var activities = await db.CourseActivities.AsNoTracking().Where(x => categoryIds.Contains(x.CategoryId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToArray(); var sheets = await db.CourseSheets.AsNoTracking().Where(x => activityIds.Contains(x.ActivityId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray(); var options = await db.CourseSheetOptions.AsNoTracking().Where(x => sheetIds.Contains(x.CourseSheetId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        return modules.Select(module => new CourseContentModuleDto(module.Id, module.Name, module.SortOrder, module.IsVisible, categories.Where(category => category.ModuleId == module.Id).Select(category => new CourseCategoryDto(category.Id, category.Name, category.Description, category.SortOrder, category.IsVisible, activities.Where(activity => activity.CategoryId == category.Id).Select(activity => new CourseActivityDto(activity.Id, activity.Name, activity.Description, activity.ActivityType, activity.EstimatedMinutes, activity.MaximumQuestions, activity.SortOrder, activity.IsVisible, sheets.Where(sheet => sheet.ActivityId == activity.Id).Select(sheet => SheetDto(sheet, activity.EstimatedMinutes, options.Where(option => option.CourseSheetId == sheet.Id))).ToArray())).ToArray())).ToArray(), module.Description)).ToArray();
    }
    public async Task<CourseModuleDto> CreateCourseModuleAsync(Guid academyId, Guid courseId, CreateCourseModuleRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        var modules = await db.CourseModules.Where(x => x.CourseId == courseId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var target = Math.Clamp(request.SortOrder, 1, modules.Count + 1);
        var item = CourseModule.Create(courseId, request.Name, target, clock.UtcNow);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearModuleOrderAsync(courseId, ct);
        for (var index = 0; index < modules.Count; index++)
        {
            modules[index].Update(modules[index].Name, index < target - 1 ? index + 1 : index + 2, modules[index].Description);
            db.Entry(modules[index]).Property(x => x.SortOrder).IsModified = true;
        }
        db.CourseModules.Add(item);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return ModuleDto(item);
    }
    public async Task<CourseModuleDto> UpdateCourseModuleAsync(Guid academyId, Guid courseId, Guid moduleId, UpdateCourseModuleRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        var modules = await db.CourseModules.Where(x => x.CourseId == courseId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = modules.SingleOrDefault(x => x.Id == moduleId) ?? throw new DomainException("course_module.not_found", "Module was not found.");
        var reordered = modules.Where(x => x.Id != moduleId).ToList();
        reordered.Insert(Math.Clamp(request.SortOrder, 1, modules.Count) - 1, item);
        item.Update(request.Name, item.SortOrder, request.Description);
        if (request.IsVisible is { } visible) item.SetVisibility(visible);
        await PersistModuleOrderAsync(courseId, reordered, ct);
        return ModuleDto(item);
    }
    public async Task<IReadOnlyCollection<CourseModuleDto>> ReorderCourseModulesAsync(Guid academyId, Guid courseId, ReorderCourseModulesRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        var modules = await db.CourseModules.Where(x => x.CourseId == courseId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var ids = request.ModuleIds?.ToArray() ?? [];
        if (ids.Length != modules.Count || ids.Distinct().Count() != ids.Length || ids.Any(id => modules.All(module => module.Id != id)))
            throw new DomainException("course_module.order_invalid", "The complete module order is required.");
        var byId = modules.ToDictionary(x => x.Id);
        var ordered = ids.Select(id => byId[id]).ToList();
        await PersistModuleOrderAsync(courseId, ordered, ct);
        return ordered.Select(ModuleDto).ToArray();
    }
    public async Task DeleteCourseModuleAsync(Guid academyId, Guid courseId, Guid moduleId, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        var module = await db.CourseModules.SingleOrDefaultAsync(x => x.Id == moduleId && x.CourseId == courseId, ct) ?? throw new DomainException("course_module.not_found", "Module was not found.");
        var categories = await db.CourseCategories.Where(x => x.ModuleId == moduleId).ToListAsync(ct);
        var categoryIds = categories.Select(x => x.Id).ToArray();
        var activities = await db.CourseActivities.Where(x => categoryIds.Contains(x.CategoryId)).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToArray();
        var sheets = await db.CourseSheets.Where(x => activityIds.Contains(x.ActivityId)).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray();
        var progress = await db.LearningContentProgresses.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var remaining = await db.CourseModules.Where(x => x.CourseId == courseId && x.Id != moduleId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        db.LearningContentProgresses.RemoveRange(progress);
        await RemoveSheetDependentsAsync(sheetIds, ct);
        db.CourseSheets.RemoveRange(sheets);
        db.CourseActivities.RemoveRange(activities);
        db.CourseCategories.RemoveRange(categories);
        db.CourseModules.Remove(module);
        await db.SaveChangesAsync(ct);
        await PersistModuleOrderAsync(courseId, remaining, ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    public async Task<CourseCategoryDto> UpdateCourseCategoryAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, UpdateCourseCategoryRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureModuleAsync(academyId, courseId, moduleId, actor, ct);
        var categories = await db.CourseCategories.Where(x => x.ModuleId == moduleId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = categories.SingleOrDefault(x => x.Id == categoryId) ?? throw new DomainException("course_category.not_found", "Category was not found.");
        var reordered = categories.Where(x => x.Id != categoryId).ToList();
        reordered.Insert(Math.Clamp(request.SortOrder, 1, categories.Count) - 1, item);
        item.Update(request.Name, request.Description, item.SortOrder);
        if (request.IsVisible is { } visible) item.SetVisibility(visible);
        await PersistCategoryOrderAsync(moduleId, reordered, ct);
        return CategoryDto(item);
    }
    public async Task<IReadOnlyCollection<CourseCategoryDto>> ReorderCourseCategoriesAsync(Guid academyId, Guid courseId, Guid moduleId, ReorderCourseCategoriesRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureModuleAsync(academyId, courseId, moduleId, actor, ct);
        var categories = await db.CourseCategories.Where(x => x.ModuleId == moduleId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var ids = request.CategoryIds?.ToArray() ?? [];
        if (ids.Length != categories.Count || ids.Distinct().Count() != ids.Length || ids.Any(id => categories.All(category => category.Id != id)))
            throw new DomainException("course_category.order_invalid", "The complete category order is required.");
        var byId = categories.ToDictionary(x => x.Id);
        var ordered = ids.Select(id => byId[id]).ToList();
        await PersistCategoryOrderAsync(moduleId, ordered, ct);
        return ordered.Select(CategoryDto).ToArray();
    }
    public async Task DeleteCourseCategoryAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid actor, CancellationToken ct)
    {
        await EnsureModuleAsync(academyId, courseId, moduleId, actor, ct);
        var category = await db.CourseCategories.SingleOrDefaultAsync(x => x.Id == categoryId && x.ModuleId == moduleId, ct) ?? throw new DomainException("course_category.not_found", "Category was not found.");
        var activities = await db.CourseActivities.Where(x => x.CategoryId == categoryId).ToListAsync(ct);
        var activityIds = activities.Select(x => x.Id).ToArray();
        var sheets = await db.CourseSheets.Where(x => activityIds.Contains(x.ActivityId)).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray();
        var progress = await db.LearningContentProgresses.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var remaining = await db.CourseCategories.Where(x => x.ModuleId == moduleId && x.Id != categoryId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        db.LearningContentProgresses.RemoveRange(progress);
        await RemoveSheetDependentsAsync(sheetIds, ct);
        db.CourseSheets.RemoveRange(sheets);
        db.CourseActivities.RemoveRange(activities);
        db.CourseCategories.Remove(category);
        await db.SaveChangesAsync(ct);
        await PersistCategoryOrderAsync(moduleId, remaining, ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    public async Task<CourseActivityDto> UpdateCourseActivityAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, UpdateCourseActivityRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCategoryAsync(academyId, courseId, moduleId, categoryId, actor, ct);
        var activities = await db.CourseActivities.Where(x => x.CategoryId == categoryId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = activities.SingleOrDefault(x => x.Id == activityId) ?? throw new DomainException("course_activity.not_found", "Activity was not found.");
        var reordered = activities.Where(x => x.Id != activityId).ToList();
        reordered.Insert(Math.Clamp(request.SortOrder, 1, activities.Count) - 1, item);
        var previousType = item.ActivityType;
        item.Update(request.Name, request.Description, request.ActivityType, request.EstimatedMinutes, request.MaximumQuestions, item.SortOrder);
        var primarySheet = await db.CourseSheets.Where(x => x.ActivityId == item.Id).OrderBy(x => x.SortOrder).FirstOrDefaultAsync(ct);
        if (item.ActivityType == CourseActivityTypes.Board)
        {
            var boardPgn = CourseActivityTypes.NormalizeBoardPgn(request.BoardPgn) ?? primarySheet?.Text1;
            if (primarySheet is null)
            {
                primarySheet = CourseSheet.Create(item.Id, "Tablero", string.Empty, boardPgn, 0, 1);
                db.CourseSheets.Add(primarySheet);
            }
            else primarySheet.Update("Tablero", string.Empty, boardPgn, 0, primarySheet.SortOrder, CourseSheetQuestionTypes.SingleChoice);
        }
        else if (previousType == CourseActivityTypes.Board && primarySheet is not null)
            primarySheet.Update("Hoja", string.Empty, null, 0, primarySheet.SortOrder, CourseSheetQuestionTypes.SingleChoice);
        if (request.IsVisible is { } visible) item.SetVisibility(visible);
        await PersistActivityOrderAsync(categoryId, reordered, ct);
        return ActivityDto(item);
    }
    public async Task<CourseActivityDto> SetCourseActivityVisibilityAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, UpdateCourseActivityVisibilityRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCategoryAsync(academyId, courseId, moduleId, categoryId, actor, ct);
        var item = await db.CourseActivities.SingleOrDefaultAsync(x => x.Id == activityId && x.CategoryId == categoryId, ct) ?? throw new DomainException("course_activity.not_found", "Activity was not found.");
        item.SetVisibility(request.IsVisible);
        db.Entry(item).Property(x => x.IsVisible).IsModified = true;
        await db.SaveChangesAsync(ct);
        await PublishCourseVisibilityAsync(courseId, item.Id, item.IsVisible, ct);
        return ActivityDto(item);
    }
    public async Task<IReadOnlyCollection<CourseActivityDto>> ReorderCourseActivitiesAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, ReorderCourseActivitiesRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCategoryAsync(academyId, courseId, moduleId, categoryId, actor, ct);
        var activities = await db.CourseActivities.Where(x => x.CategoryId == categoryId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var ids = request.ActivityIds?.ToArray() ?? [];
        if (ids.Length != activities.Count || ids.Distinct().Count() != ids.Length || ids.Any(id => activities.All(activity => activity.Id != id)))
            throw new DomainException("course_activity.order_invalid", "The complete activity order is required.");
        var byId = activities.ToDictionary(x => x.Id);
        var ordered = ids.Select(id => byId[id]).ToList();
        await PersistActivityOrderAsync(categoryId, ordered, ct);
        return ordered.Select(item => ActivityDto(item)).ToArray();
    }
    public async Task DeleteCourseActivityAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid actor, CancellationToken ct)
    {
        await EnsureCategoryAsync(academyId, courseId, moduleId, categoryId, actor, ct);
        var activity = await db.CourseActivities.SingleOrDefaultAsync(x => x.Id == activityId && x.CategoryId == categoryId, ct) ?? throw new DomainException("course_activity.not_found", "Activity was not found.");
        var sheets = await db.CourseSheets.Where(x => x.ActivityId == activityId).ToListAsync(ct);
        var sheetIds = sheets.Select(x => x.Id).ToArray();
        var progress = await db.LearningContentProgresses.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var remaining = await db.CourseActivities.Where(x => x.CategoryId == categoryId && x.Id != activityId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        db.LearningContentProgresses.RemoveRange(progress);
        await RemoveSheetDependentsAsync(sheetIds, ct);
        db.CourseSheets.RemoveRange(sheets);
        db.CourseActivities.Remove(activity);
        await db.SaveChangesAsync(ct);
        await PersistActivityOrderAsync(categoryId, remaining, ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    public async Task<CourseSheetDto> UpdateCourseSheetAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, UpdateCourseSheetRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        if (!await CourseContainsActivityAsync(courseId, moduleId, categoryId, activityId, ct)) throw new DomainException("course_activity.not_found", "Activity was not found.");
        var sheets = await db.CourseSheets.Where(x => x.ActivityId == activityId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = sheets.SingleOrDefault(x => x.Id == sheetId) ?? throw new DomainException("course_sheet.not_found", "Sheet was not found.");
        var reordered = sheets.Where(x => x.Id != sheetId).ToList();
        var target = Math.Clamp(request.SortOrder, 1, sheets.Count);
        item.Update(request.Name, request.Description, request.Text1, request.Score, target, CourseSheetQuestionTypes.Parse(request.QuestionType));
        reordered.Insert(target - 1, item);
        await PersistSheetOrderAsync(activityId, reordered, ct);
        return await SheetDtoAsync(item, ct);
    }
    public async Task<IReadOnlyCollection<CourseSheetDto>> ReorderCourseSheetsAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, ReorderCourseSheetsRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        if (!await CourseContainsActivityAsync(courseId, moduleId, categoryId, activityId, ct)) throw new DomainException("course_activity.not_found", "Activity was not found.");
        var sheets = await db.CourseSheets.Where(x => x.ActivityId == activityId).ToListAsync(ct);
        var requested = request.SheetIds?.ToArray() ?? [];
        if (requested.Length != sheets.Count || requested.Distinct().Count() != sheets.Count || requested.Any(id => sheets.All(x => x.Id != id))) throw new DomainException("course_sheet.invalid_order", "The order must contain every sheet exactly once.");
        var ordered = requested.Select(id => sheets.Single(x => x.Id == id)).ToList();
        await PersistSheetOrderAsync(activityId, ordered, ct);
        return await MapSheetsAsync(ordered, ct);
    }
    public async Task DeleteCourseSheetAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        if (!await CourseContainsActivityAsync(courseId, moduleId, categoryId, activityId, ct)) throw new DomainException("course_activity.not_found", "Activity was not found.");
        var sheets = await db.CourseSheets.Where(x => x.ActivityId == activityId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = sheets.SingleOrDefault(x => x.Id == sheetId) ?? throw new DomainException("course_sheet.not_found", "Sheet was not found.");
        if (sheets.Count == 1) throw new DomainException("course_sheet.last_sheet", "An activity must keep at least one sheet.");
        var progress = await db.LearningContentProgresses.Where(x => x.CourseSheetId == sheetId).ToListAsync(ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        db.LearningContentProgresses.RemoveRange(progress);
        await RemoveSheetDependentsAsync([sheetId], ct);
        db.CourseSheets.Remove(item);
        await db.SaveChangesAsync(ct);
        await PersistSheetOrderAsync(activityId, sheets.Where(x => x.Id != sheetId).ToList(), ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    public async Task<CourseSheetOptionDto> CreateCourseSheetOptionAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, CreateCourseSheetOptionRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureSheetAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, actor, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var target = Math.Clamp(request.SortOrder, 1, options.Count + 1);
        var item = CourseSheetOption.Create(sheetId, request.Name, request.Description, request.IsCorrect, target);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearOptionOrderAsync(sheetId, ct);
        options.Insert(target - 1, item);
        db.CourseSheetOptions.Add(item);
        for (var index = 0; index < options.Count; index++) if (options[index] != item) { options[index].SetSortOrder(index + 1); db.Entry(options[index]).Property(x => x.SortOrder).IsModified = true; }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return OptionDto(item);
    }
    public async Task<CourseSheetOptionDto> UpdateCourseSheetOptionAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, Guid optionId, UpdateCourseSheetOptionRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureSheetAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, actor, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = options.SingleOrDefault(x => x.Id == optionId) ?? throw new DomainException("course_sheet_option.not_found", "Sheet option was not found.");
        var ordered = options.Where(x => x.Id != optionId).ToList();
        var target = Math.Clamp(request.SortOrder, 1, options.Count);
        item.Update(request.Name, request.Description, request.IsCorrect, target);
        ordered.Insert(target - 1, item);
        await PersistOptionOrderAsync(sheetId, ordered, ct);
        return OptionDto(item);
    }
    public async Task<IReadOnlyCollection<CourseSheetOptionDto>> ReorderCourseSheetOptionsAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, ReorderCourseSheetOptionsRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureSheetAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, actor, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).ToListAsync(ct);
        var requested = request.OptionIds?.ToArray() ?? [];
        if (requested.Length != options.Count || requested.Distinct().Count() != options.Count || requested.Any(id => options.All(x => x.Id != id))) throw new DomainException("course_sheet_option.invalid_order", "The order must contain every option exactly once.");
        var ordered = requested.Select(id => options.Single(x => x.Id == id)).ToList();
        await PersistOptionOrderAsync(sheetId, ordered, ct);
        return ordered.Select(OptionDto).ToArray();
    }
    public async Task DeleteCourseSheetOptionAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, Guid optionId, Guid actor, CancellationToken ct)
    {
        await EnsureSheetAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, actor, ct);
        var options = await db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var item = options.SingleOrDefault(x => x.Id == optionId) ?? throw new DomainException("course_sheet_option.not_found", "Sheet option was not found.");
        if (await db.CourseSheetResponses.AnyAsync(x => x.CourseSheetOptionId == optionId, ct)) throw new DomainException("course_sheet_option.has_results", "An option with student results cannot be deleted.");
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        db.CourseSheetOptions.Remove(item);
        await db.SaveChangesAsync(ct);
        await PersistOptionOrderAsync(sheetId, options.Where(x => x.Id != optionId).ToList(), ct, transaction is null);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    public async Task<IReadOnlyCollection<CourseSheetResultDto>> ListCourseSheetResultsAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, Guid actor, CancellationToken ct)
    {
        await EnsureSheetAsync(academyId, courseId, moduleId, categoryId, activityId, sheetId, actor, ct);
        var results = await db.CourseSheetResults.AsNoTracking().Where(x => x.CourseSheetId == sheetId).OrderByDescending(x => x.SubmittedAtUtc).ToListAsync(ct);
        var ids = results.Select(x => x.Id).ToArray();
        var responses = await db.CourseSheetResponses.AsNoTracking().Where(x => ids.Contains(x.CourseSheetResultId)).ToListAsync(ct);
        return results.Select(result => new CourseSheetResultDto(result.Id, result.CourseSheetId, result.EnrollmentId, result.StudentUserId, result.Score, result.IsCorrect, result.ElapsedSeconds, result.SubmittedAtUtc, responses.Where(x => x.CourseSheetResultId == result.Id).Select(x => x.CourseSheetOptionId).ToArray())).ToArray();
    }
    public async Task<CourseCategoryDto> CreateCourseCategoryAsync(Guid academyId, Guid courseId, Guid moduleId, CreateCourseCategoryRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureModuleAsync(academyId, courseId, moduleId, actor, ct);
        var categories = await db.CourseCategories.Where(x => x.ModuleId == moduleId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var target = Math.Clamp(request.SortOrder, 1, categories.Count + 1);
        var item = CourseCategory.Create(moduleId, request.Name, request.Description, target);
        var activity = CourseActivity.Create(item.Id, "Actividad", string.Empty, CourseActivityTypes.Board, 0, null, 1);
        var sheet = CourseSheet.Create(activity.Id, "Hoja", string.Empty, null, 0, 1);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearCategoryOrderAsync(moduleId, ct);
        for (var index = 0; index < categories.Count; index++)
        {
            categories[index].Update(categories[index].Name, categories[index].Description, index < target - 1 ? index + 1 : index + 2);
            db.Entry(categories[index]).Property(x => x.SortOrder).IsModified = true;
        }
        db.CourseCategories.Add(item);
        db.CourseActivities.Add(activity);
        db.CourseSheets.Add(sheet);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        var sheetDto = new CourseSheetDto(sheet.Id, sheet.Name, sheet.Description, sheet.Text1, sheet.Score, sheet.SortOrder);
        var activityDto = new CourseActivityDto(activity.Id, activity.Name, activity.Description, activity.ActivityType, activity.EstimatedMinutes, activity.MaximumQuestions, activity.SortOrder, activity.IsVisible, [sheetDto]);
        return new CourseCategoryDto(item.Id, item.Name, item.Description, item.SortOrder, item.IsVisible, [activityDto]);
    }
    public async Task<CourseActivityDto> CreateCourseActivityAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, CreateCourseActivityRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCategoryAsync(academyId, courseId, moduleId, categoryId, actor, ct);
        var activities = await db.CourseActivities.Where(x => x.CategoryId == categoryId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var target = Math.Clamp(request.SortOrder, 1, activities.Count + 1);
        var item = CourseActivity.Create(categoryId, request.Name, request.Description, request.ActivityType, request.EstimatedMinutes, request.MaximumQuestions, target);
        var boardPgn = item.ActivityType == CourseActivityTypes.Board ? CourseActivityTypes.NormalizeBoardPgn(request.BoardPgn) : null;
        var sheet = CourseSheet.Create(item.Id, item.ActivityType == CourseActivityTypes.Board ? "Tablero" : "Hoja", string.Empty, boardPgn, 0, 1);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearActivityOrderAsync(categoryId, ct);
        for (var index = 0; index < activities.Count; index++)
        {
            activities[index].Update(activities[index].Name, activities[index].Description, activities[index].ActivityType, activities[index].EstimatedMinutes, activities[index].MaximumQuestions, index < target - 1 ? index + 1 : index + 2);
            db.Entry(activities[index]).Property(x => x.SortOrder).IsModified = true;
        }
        db.CourseActivities.Add(item);
        db.CourseSheets.Add(sheet);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return ActivityDto(item, [new CourseSheetDto(sheet.Id, sheet.Name, sheet.Description, sheet.Text1, sheet.Score, sheet.SortOrder)]);
    }
    public async Task<CourseSheetDto> CreateCourseSheetAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, CreateCourseSheetRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        if (!await CourseContainsActivityAsync(courseId, moduleId, categoryId, activityId, ct)) throw new DomainException("course_activity.not_found", "Activity was not found.");
        var sheets = await db.CourseSheets.Where(x => x.ActivityId == activityId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var target = Math.Clamp(request.SortOrder, 1, sheets.Count + 1);
        var item = CourseSheet.Create(activityId, request.Name, request.Description, request.Text1, request.Score, target, CourseSheetQuestionTypes.Parse(request.QuestionType));
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearSheetOrderAsync(activityId, ct);
        sheets.Insert(target - 1, item);
        db.CourseSheets.Add(item);
        for (var index = 0; index < sheets.Count; index++) if (sheets[index] != item) { sheets[index].SetSortOrder(index + 1); db.Entry(sheets[index]).Property(x => x.SortOrder).IsModified = true; }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await SheetDtoAsync(item, ct);
    }
    public async Task<IReadOnlyCollection<CourseOfferingDto>> ListOfferingsAsync(Guid academyId, Guid courseId, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        var offerings = await db.CourseOfferings.AsNoTracking().Where(x => x.AcademyId == academyId && x.CourseId == courseId).OrderByDescending(x => x.StartsAtUtc).ToListAsync(ct);
        var ids = offerings.Select(x => x.Id).ToArray();
        var openOfferingIds = await db.ClassroomSessions.AsNoTracking().Where(x => ids.Contains(x.OfferingId) && x.Status == ClassroomStatus.Open).Select(x => x.OfferingId).Distinct().ToListAsync(ct);
        return offerings.Select(item => Map(item, openOfferingIds.Contains(item.Id) ? "InSession" : "Inactive")).ToArray();
    }
    public async Task<IReadOnlyCollection<AcademyTeacherDto>> ListAcademyTeachersAsync(Guid academyId, Guid actor, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        var owner = await db.Users.AsNoTracking().SingleOrDefaultAsync(x => x.Id == academy.OwnerUserId, ct);
        var teachers = await (from membership in db.AcademyMemberships.AsNoTracking()
                              join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                              where membership.AcademyId == academyId && membership.IsTeacher && membership.LeftAtUtc == null && user.IsActive
                              orderby user.DisplayName, user.Email
                              select new AcademyTeacherDto(user.Id, user.DisplayName, user.Email, membership.JoinedAtUtc)).ToListAsync(ct);
        if (owner is not null && teachers.All(x => x.Id != owner.Id))
            teachers.Insert(0, new AcademyTeacherDto(owner.Id, owner.DisplayName, owner.Email, academy.CreatedAtUtc, true));
        return teachers;
    }
    public async Task<IReadOnlyCollection<AcademyTeacherCandidateDto>> SearchAcademyTeacherCandidatesAsync(Guid academyId, string? search, Guid actor, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        var term = search?.Trim() ?? string.Empty;
        if (term.Length < 2) return [];
        return await db.Users.AsNoTracking()
            .Where(user => user.IsActive && user.Id != academy.OwnerUserId
                && (user.DisplayName.Contains(term) || user.Email.Contains(term))
                && !db.AcademyMemberships.Any(membership => membership.AcademyId == academyId && membership.UserId == user.Id && membership.IsTeacher && membership.LeftAtUtc == null))
            .OrderBy(user => user.DisplayName).ThenBy(user => user.Email).Take(20)
            .Select(user => new AcademyTeacherCandidateDto(user.Id, user.DisplayName, user.Email)).ToListAsync(ct);
    }
    public async Task<AcademyTeacherDto> AddAcademyTeacherAsync(Guid academyId, AddAcademyTeacherRequest request, Guid actor, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        if (request.UserId == academy.OwnerUserId) throw new DomainException("academy_teacher.owner_implicit", "The academy owner is already a teacher of the academy.");
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == request.UserId && x.IsActive, ct)
            ?? throw new DomainException("academy_teacher.user_not_found", "The active user was not found.");
        var membership = await db.AcademyMemberships.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.UserId == request.UserId, ct);
        if (membership is null)
        {
            membership = AcademyMembership.Join(academyId, request.UserId, clock.UtcNow);
            db.AcademyMemberships.Add(membership);
        }
        membership.AssignTeacher(clock.UtcNow);
        await EnsureTeacherRoleAsync(user.Id, ct);
        await db.SaveChangesAsync(ct);
        return new AcademyTeacherDto(user.Id, user.DisplayName, user.Email, membership.JoinedAtUtc);
    }
    public async Task RemoveAcademyTeacherAsync(Guid academyId, Guid teacherUserId, Guid actor, CancellationToken ct)
    {
        var academy = await OwnedAcademyAsync(academyId, actor, ct);
        if (teacherUserId == academy.OwnerUserId) throw new DomainException("academy_teacher.owner_required", "The academy owner cannot be removed as teacher.");
        var membership = await db.AcademyMemberships.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.UserId == teacherUserId && x.IsTeacher && x.LeftAtUtc == null, ct)
            ?? throw new DomainException("academy_teacher.not_found", "The academy teacher was not found.");
        if (await db.CourseOfferings.AnyAsync(x => x.AcademyId == academyId && x.TeacherUserId == teacherUserId, ct))
            throw new DomainException("academy_teacher.assigned_to_groups", "Reassign the teacher's groups before removing the teacher from the academy.");
        membership.RevokeTeacher();
        await db.SaveChangesAsync(ct);
    }
    public async Task<IReadOnlyCollection<AcademyOfferingTeacherDto>> ListOfferingTeachersAsync(Guid academyId, Guid actor, CancellationToken ct)
    {
        var teachers = await ListAcademyTeachersAsync(academyId, actor, ct);
        return teachers.Select(x => new AcademyOfferingTeacherDto(x.Id, x.DisplayName, x.Email)).ToArray();
    }
    public async Task<CourseOfferingDto> CreateOfferingAsync(Guid academyId, Guid courseId, CreateCourseOfferingRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        EnsureSchedule(request.Schedule);
        var teacherId = request.TeacherUserId ?? actor;
        await EnsureTeacherInAcademyAsync(academyId, teacherId, ct);
        if (!Enum.TryParse<OfferingClassroomMode>(request.ClassroomMode, true, out var classroomMode))
            throw new DomainException("classroom.invalid_mode", "The classroom mode is invalid.");

        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var endsAtUtc = classroomMode == OfferingClassroomMode.Free ? FreeOfferingEndUtc : request.EndsAtUtc;
        var offering = CourseOffering.Create(academyId, courseId, teacherId, request.Name, request.Description, request.StartsAtUtc, endsAtUtc, request.Amount, request.SessionCount, request.Capacity, request.Schedule, ParsePaymentMode(request.PaymentMode), request.PaymentFrequency, ParsePaymentFrequencyUnit(request.PaymentFrequencyUnit), request.MeetingLink);
        offering.ConfigureClassroom(classroomMode, classroomMode == OfferingClassroomMode.Free ? request.StartsAtUtc : null);
        db.CourseOfferings.Add(offering);

        if (classroomMode == OfferingClassroomMode.Free)
        {
            var startsAt = offering.ClassroomAvailableFromUtc!.Value;
            var endsAt = startsAt.AddHours(1) < offering.EndsAtUtc ? startsAt.AddHours(1) : offering.EndsAtUtc;
            var hasConflict = await db.ClassroomSessions.AnyAsync(item =>
                item.TeacherUserId == teacherId && item.Status != ClassroomStatus.Cancelled &&
                startsAt < item.EndsAtUtc && endsAt > item.StartsAtUtc, ct);
            if (hasConflict) throw new DomainException("classroom.schedule_conflict", "The free classroom availability overlaps the teacher's active schedule.");
            db.ClassroomSessions.Add(ClassroomSession.Create(academyId, offering.Id, teacherId, startsAt, endsAt, jitsi.Value.Domain));
        }

        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(offering);
    }
    public async Task<CourseOfferingDto> UpdateOfferingAsync(Guid academyId, Guid offeringId, UpdateCourseOfferingRequest request, Guid actor, CancellationToken ct)
    {
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        if (await db.Enrollments.AnyAsync(x => x.OfferingId == offeringId, ct) || await db.ClassroomSessions.AnyAsync(x => x.OfferingId == offeringId, ct)) throw new DomainException("offering.configuration_locked", "An offering with enrollments or classroom sessions cannot change its terms.");
        if (offering.IsPublic && request.EndsAtUtc <= clock.UtcNow) throw new DomainException("offering.publication_requirements", "A public offering must remain current.");
        await EnsureTeacherInAcademyAsync(academyId, request.TeacherUserId, ct);
        EnsureSchedule(request.Schedule);
        offering.Update(request.TeacherUserId, request.Name, request.Description, request.StartsAtUtc, request.EndsAtUtc, request.Amount, request.SessionCount, request.Capacity, request.Schedule, ParsePaymentMode(request.PaymentMode), request.PaymentFrequency, ParsePaymentFrequencyUnit(request.PaymentFrequencyUnit), request.MeetingLink);
        await db.SaveChangesAsync(ct);
        return Map(offering);
    }
    public async Task<CourseOfferingDto> AssignOfferingTeacherAsync(Guid academyId, Guid offeringId, AssignCourseOfferingTeacherRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var offering = await db.CourseOfferings.SingleOrDefaultAsync(x => x.Id == offeringId && x.AcademyId == academyId, ct)
            ?? throw new DomainException("offering.not_found", "Offering was not found.");
        await EnsureTeacherInAcademyAsync(academyId, request.TeacherUserId, ct);

        var activeSessions = await db.ClassroomSessions
            .Where(x => x.AcademyId == academyId && x.OfferingId == offeringId && (x.Status == ClassroomStatus.Scheduled || x.Status == ClassroomStatus.Open))
            .ToListAsync(ct);
        foreach (var session in activeSessions)
        {
            var hasConflict = await db.ClassroomSessions.AsNoTracking().AnyAsync(x =>
                x.Id != session.Id &&
                x.OfferingId != offeringId &&
                x.TeacherUserId == request.TeacherUserId &&
                x.Status != ClassroomStatus.Cancelled &&
                session.StartsAtUtc < x.EndsAtUtc &&
                session.EndsAtUtc > x.StartsAtUtc,
                ct);
            if (hasConflict) throw new DomainException("classroom.schedule_conflict", "An active classroom session overlaps the selected teacher's schedule.");
        }

        offering.AssignTeacher(request.TeacherUserId);
        foreach (var session in activeSessions) session.AssignTeacher(request.TeacherUserId);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(offering, activeSessions.Any(x => x.Status == ClassroomStatus.Open) ? "InSession" : "Inactive");
    }
    public async Task<CourseOfferingDto> UpdateOfferingPublicationAsync(Guid academyId, Guid offeringId, UpdateCourseOfferingPublicationRequest request, Guid actor, CancellationToken ct)
    {
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        if (request.IsPublic && (!await db.Academies.AsNoTracking().AnyAsync(x => x.Id == academyId && x.IsActive, ct) || !await db.AcademyCourses.AsNoTracking().AnyAsync(x => x.Id == offering.CourseId && x.AcademyId == academyId && x.IsActive, ct) || offering.EndsAtUtc <= clock.UtcNow)) throw new DomainException("offering.publication_requirements", "The academy, course and offering must be active and current before publication.");
        offering.SetPublication(request.IsPublic);
        await db.SaveChangesAsync(ct);
        return Map(offering);
    }
    public async Task<CourseOfferingDto> UpdateOfferingStatusAsync(Guid academyId, Guid offeringId, UpdateCourseOfferingStatusRequest request, Guid actor, CancellationToken ct)
    {
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        if (!Enum.TryParse<OfferingStatus>(request.Status, true, out var status) || status == OfferingStatus.Draft) throw new DomainException("offering.invalid_status", "The offering status is invalid.");
        offering.SetStatus(status);
        await db.SaveChangesAsync(ct);
        return Map(offering);
    }
    public async Task<CourseOfferingDto> UpdateOfferingClassroomConfigurationAsync(Guid academyId, Guid offeringId, UpdateOfferingClassroomConfigurationRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        if (!Enum.TryParse<OfferingClassroomMode>(request.Mode, true, out var mode))
            throw new DomainException("classroom.invalid_mode", "The classroom mode is invalid.");

        var activeSessions = await db.ClassroomSessions
            .Where(item => item.OfferingId == offeringId && item.Status != ClassroomStatus.Cancelled)
            .OrderBy(item => item.StartsAtUtc)
            .ToListAsync(ct);
        var configurationChanged = offering.ClassroomMode != mode || offering.ClassroomAvailableFromUtc != request.AvailableFromUtc;
        if (configurationChanged && activeSessions.Any(item => item.Status == ClassroomStatus.Open))
            throw new DomainException("classroom.configuration_has_open_session", "Close the current classroom before changing its mode or availability.");
        if (configurationChanged)
        {
            foreach (var session in activeSessions.Where(item => item.Status == ClassroomStatus.Scheduled)) session.Cancel();
            activeSessions.Clear();
        }

        offering.ConfigureClassroom(mode, request.AvailableFromUtc);
        if (mode == OfferingClassroomMode.Free && activeSessions.Count == 0)
        {
            var startsAt = offering.ClassroomAvailableFromUtc!.Value;
            var endsAt = startsAt.AddHours(1) < offering.EndsAtUtc ? startsAt.AddHours(1) : offering.EndsAtUtc;
            var hasConflict = await db.ClassroomSessions.AnyAsync(item =>
                item.TeacherUserId == offering.TeacherUserId && item.Status != ClassroomStatus.Cancelled &&
                startsAt < item.EndsAtUtc && endsAt > item.StartsAtUtc, ct);
            if (hasConflict) throw new DomainException("classroom.schedule_conflict", "The free classroom availability overlaps the teacher's active schedule.");
            db.ClassroomSessions.Add(ClassroomSession.Create(academyId, offeringId, offering.TeacherUserId, startsAt, endsAt, jitsi.Value.Domain));
        }
        await db.SaveChangesAsync(ct);
        return Map(offering);
    }
    public async Task<IReadOnlyCollection<EnrollmentDto>> ListEnrollmentsAsync(Guid academyId, Guid offeringId, Guid actor, CancellationToken ct)
    {
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        var rows = await (from enrollment in db.Enrollments.AsNoTracking()
                          join student in db.Users.AsNoTracking() on enrollment.StudentUserId equals student.Id
                          where enrollment.AcademyId == academyId && enrollment.OfferingId == offeringId
                          orderby enrollment.CreatedAtUtc descending
                          select new EnrollmentDto(enrollment.Id, enrollment.AcademyId, enrollment.OfferingId, enrollment.StudentUserId, student.DisplayName, student.Email, enrollment.Status.ToString(), enrollment.Amount, enrollment.AvailableSessions, enrollment.CreatedAtUtc)).ToListAsync(ct);
        return rows;
    }
    public async Task<IReadOnlyCollection<AcademyStudentEnrollmentDto>> ListAcademyStudentEnrollmentsAsync(Guid academyId, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        return await (from enrollment in db.Enrollments.AsNoTracking()
                      join offering in db.CourseOfferings.AsNoTracking() on enrollment.OfferingId equals offering.Id
                      join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
                      join student in db.Users.AsNoTracking() on enrollment.StudentUserId equals student.Id
                      where enrollment.AcademyId == academyId && offering.AcademyId == academyId && course.AcademyId == academyId
                      orderby student.DisplayName, course.Name, offering.StartsAtUtc descending
                      select new AcademyStudentEnrollmentDto(enrollment.Id, enrollment.AcademyId, course.Id, course.Code, course.Name, offering.Id, offering.Name, enrollment.StudentUserId, student.DisplayName, student.Email, enrollment.Status.ToString(), enrollment.Amount, enrollment.AvailableSessions, enrollment.CreatedAtUtc)).ToListAsync(ct);
    }
    public async Task<EnrollmentDto> CreateEnrollmentAsync(Guid academyId, Guid offeringId, CreateEnrollmentRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        if (offering.Status != OfferingStatus.Open) throw new DomainException("enrollment.offering_closed", "The offering is not open for enrollment.");
        var student = await db.Users.SingleOrDefaultAsync(x => x.Id == request.StudentUserId && x.IsActive, ct) ?? throw new DomainException("enrollment.student_not_found", "Student was not found.");
        var existing = await db.Enrollments.SingleOrDefaultAsync(x => x.OfferingId == offeringId && x.StudentUserId == request.StudentUserId, ct);
        if (existing is not null) return new EnrollmentDto(existing.Id, existing.AcademyId, existing.OfferingId, existing.StudentUserId, student.DisplayName, student.Email, existing.Status.ToString(), existing.Amount, existing.AvailableSessions, existing.CreatedAtUtc);
        if (offering.Capacity > 0 && await db.Enrollments.AsNoTracking().CountAsync(x => x.OfferingId == offeringId && (x.Status == EnrollmentStatus.Active || x.Status == EnrollmentStatus.Pending || x.Status == EnrollmentStatus.Suspended), ct) >= offering.Capacity) throw new DomainException("enrollment.offering_full", "The offering has reached its capacity.");
        var enrollment = Enrollment.Create(academyId, offeringId, student.Id, offering.Amount, offering.SessionCount, clock.UtcNow);
        if (!await db.UserRoles.AnyAsync(x => x.UserId == student.Id && x.Role == Chess.Domain.Identity.SystemRole.Student, ct)) db.UserRoles.Add(Chess.Domain.Identity.UserRoleAssignment.Create(student.Id, Chess.Domain.Identity.SystemRole.Student, clock.UtcNow));
        db.Enrollments.Add(enrollment);
        if (offering.PaymentMode == OfferingPaymentMode.Subscription)
            db.EnrollmentSubscriptions.Add(EnrollmentSubscription.Create(enrollment.Id, enrollment.AcademyId, enrollment.StudentUserId, enrollment.Amount, offering.PaymentFrequency!.Value, offering.PaymentFrequencyUnit!.Value, clock.UtcNow));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new EnrollmentDto(enrollment.Id, enrollment.AcademyId, enrollment.OfferingId, enrollment.StudentUserId, student.DisplayName, student.Email, enrollment.Status.ToString(), enrollment.Amount, enrollment.AvailableSessions, enrollment.CreatedAtUtc);
    }
    public async Task<EnrollmentDto> UpdateEnrollmentStatusAsync(Guid academyId, Guid offeringId, Guid enrollmentId, UpdateEnrollmentStatusRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.Id == enrollmentId && x.AcademyId == academyId && x.OfferingId == offeringId, ct)
            ?? throw new DomainException("enrollment.not_found", "Enrollment was not found.");
        if (!Enum.TryParse<EnrollmentStatus>(request.Status, true, out var status)) throw new DomainException("enrollment.invalid_status", "The enrollment status is invalid.");
        switch (status)
        {
            case EnrollmentStatus.Suspended: enrollment.Suspend(); break;
            case EnrollmentStatus.Active: enrollment.Resume(); break;
            case EnrollmentStatus.Completed: enrollment.Complete(); break;
            case EnrollmentStatus.Cancelled: enrollment.Cancel(); break;
            default: throw new DomainException("enrollment.invalid_status", "Pending enrollments are activated exclusively by the payment flow.");
        }
        await db.SaveChangesAsync(ct);
        var student = await db.Users.AsNoTracking().SingleAsync(x => x.Id == enrollment.StudentUserId, ct);
        return new EnrollmentDto(enrollment.Id, enrollment.AcademyId, enrollment.OfferingId, enrollment.StudentUserId, student.DisplayName, student.Email, enrollment.Status.ToString(), enrollment.Amount, enrollment.AvailableSessions, enrollment.CreatedAtUtc);
    }
    public async Task<IReadOnlyCollection<AdminClassroomOverviewDto>> ListClassroomOverviewAsync(Guid actor, CancellationToken ct)
    {
        var isAdministrator = await academyAccess.IsAdministratorAsync(actor, ct);
        var rows = await (from session in db.ClassroomSessions.AsNoTracking()
                          join offering in db.CourseOfferings.AsNoTracking() on session.OfferingId equals offering.Id
                          join course in db.AcademyCourses.AsNoTracking() on offering.CourseId equals course.Id
                          join academy in db.Academies.AsNoTracking() on session.AcademyId equals academy.Id
                          join owner in db.Users.AsNoTracking() on academy.OwnerUserId equals owner.Id
                          join teacher in db.Users.AsNoTracking() on session.TeacherUserId equals teacher.Id
                          where isAdministrator || academy.OwnerUserId == actor
                          orderby session.StartsAtUtc descending
                          select new
                          {
                              Session = session,
                              AcademyName = academy.Name,
                              academy.OwnerUserId,
                              OwnerDisplayName = owner.DisplayName,
                              OwnerUserName = owner.Email,
                              CourseId = course.Id,
                              CourseCode = course.Code,
                              CourseName = course.Name,
                              OfferingId = offering.Id,
                              OfferingName = offering.Name,
                              TeacherDisplayName = teacher.DisplayName,
                              EnrolledStudents = db.Enrollments.Count(enrollment => enrollment.OfferingId == offering.Id && enrollment.Status == EnrollmentStatus.Active),
                              AttendedStudents = db.ClassroomAttendances.Count(attendance => attendance.ClassroomSessionId == session.Id && attendance.JoinedAtUtc != null)
                          }).ToListAsync(ct);

        return rows.Select(row => new AdminClassroomOverviewDto(
            row.Session.Id,
            row.Session.AcademyId,
            row.AcademyName,
            row.OwnerUserId,
            row.OwnerDisplayName,
            row.OwnerUserName,
            row.CourseId,
            row.CourseCode,
            row.CourseName,
            row.OfferingId,
            row.OfferingName,
            row.Session.TeacherUserId,
            row.TeacherDisplayName,
            row.Session.StartsAtUtc,
            row.Session.EndsAtUtc,
            row.Session.Status.ToString(),
            row.Session.IsTransmissionActive,
            row.EnrolledStudents,
            row.AttendedStudents,
            row.Session.PublicMeetingUrl(jitsi.Value.Domain) ?? string.Empty)).ToArray();
    }
    public async Task<IReadOnlyCollection<ClassroomSessionDto>> ListClassroomSessionsAsync(Guid academyId, Guid offeringId, Guid actor, CancellationToken ct)
    { await EnsureOfferingAsync(academyId, offeringId, actor, ct); return (await db.ClassroomSessions.AsNoTracking().Where(x => x.AcademyId == academyId && x.OfferingId == offeringId).OrderBy(x => x.StartsAtUtc).ToListAsync(ct)).Select(Map).ToArray(); }
    public async Task<ClassroomSessionDto> CreateClassroomSessionAsync(Guid academyId, Guid offeringId, CreateClassroomSessionRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        if (offering.Status != OfferingStatus.Open) throw new DomainException("classroom.offering_closed", "The offering must be open to schedule a classroom.");
        EnsureSessionWithinOffering(offering, request.StartsAtUtc, request.EndsAtUtc);
        await EnsureSessionCapacityAsync(offering, 1, ct);
        if (await db.ClassroomSessions.AnyAsync(x => x.TeacherUserId == offering.TeacherUserId && x.Status != ClassroomStatus.Cancelled && request.StartsAtUtc < x.EndsAtUtc && request.EndsAtUtc > x.StartsAtUtc, ct)) throw new DomainException("classroom.schedule_conflict", "The classroom session overlaps the teacher's active schedule.");
        var session = ClassroomSession.Create(academyId, offeringId, offering.TeacherUserId, request.StartsAtUtc, request.EndsAtUtc, jitsi.Value.Domain);
        db.ClassroomSessions.Add(session);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return Map(session);
    }
    public async Task<IReadOnlyCollection<ClassroomSessionDto>> CreateRecurringClassroomSessionsAsync(Guid academyId, Guid offeringId, CreateRecurringClassroomSessionsRequest request, Guid actor, CancellationToken ct)
    {
        await EnsureOwnerAsync(academyId, actor, ct);
        if (request.Occurrences is < 2 or > 52 || request.IntervalDays is < 1 or > 28 || request.FirstEndsAtUtc <= request.FirstStartsAtUtc) throw new DomainException("classroom.invalid_recurrence", "Recurrence requires 2 to 52 sessions, an interval from 1 to 28 days, and valid times.");
        var duration = request.FirstEndsAtUtc - request.FirstStartsAtUtc;
        if (duration >= TimeSpan.FromDays(request.IntervalDays)) throw new DomainException("classroom.invalid_recurrence", "Each recurring session must end before the next one starts.");
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var offering = await EnsureOfferingAsync(academyId, offeringId, actor, ct);
        if (offering.Status != OfferingStatus.Open) throw new DomainException("classroom.offering_closed", "The offering must be open to schedule a classroom.");
        var slots = Enumerable.Range(0, request.Occurrences).Select(index => (StartsAtUtc: request.FirstStartsAtUtc.AddDays(index * request.IntervalDays), EndsAtUtc: request.FirstEndsAtUtc.AddDays(index * request.IntervalDays))).ToArray();
        await EnsureSessionCapacityAsync(offering, slots.Length, ct);
        foreach (var slot in slots)
        {
            EnsureSessionWithinOffering(offering, slot.StartsAtUtc, slot.EndsAtUtc);
            if (await db.ClassroomSessions.AnyAsync(x => x.TeacherUserId == offering.TeacherUserId && x.Status != ClassroomStatus.Cancelled && slot.StartsAtUtc < x.EndsAtUtc && slot.EndsAtUtc > x.StartsAtUtc, ct)) throw new DomainException("classroom.schedule_conflict", "A recurring classroom session overlaps the teacher's active schedule.");
        }
        var sessions = slots.Select(slot => ClassroomSession.Create(academyId, offeringId, offering.TeacherUserId, slot.StartsAtUtc, slot.EndsAtUtc, jitsi.Value.Domain)).ToArray();
        db.ClassroomSessions.AddRange(sessions);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return sessions.Select(Map).ToArray();
    }
    public async Task<ClassroomSessionDto> CloseClassroomSessionAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status == ClassroomStatus.Closed) return Map(session);
        session.Close();
        foreach (var attendance in await db.ClassroomAttendances.Where(item => item.ClassroomSessionId == session.Id).ToListAsync(ct))
            attendance.ClearModeration(clock.UtcNow);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
            if (durable.Status == ClassroomStatus.Closed) return Map(durable);
            throw new DomainException("classroom.concurrent_update", "The classroom changed while it was being closed.");
        }
        return Map(session);
    }
    public async Task<ClassroomSessionDto> CancelClassroomSessionAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status == ClassroomStatus.Cancelled) return Map(session);
        session.Cancel();
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
            if (durable.Status == ClassroomStatus.Cancelled) return Map(durable);
            throw new DomainException("classroom.concurrent_update", "The classroom changed while it was being cancelled.");
        }
        return Map(session);
    }
    public async Task<IReadOnlyCollection<ClassroomAttendanceDto>> ListClassroomAttendanceAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        var rows = await (from attendance in db.ClassroomAttendances.AsNoTracking() join student in db.Users.AsNoTracking() on attendance.StudentUserId equals student.Id where attendance.ClassroomSessionId == sessionId orderby attendance.JoinedAtUtc select new { Attendance = attendance, StudentName = student.DisplayName, StudentEmail = student.Email }).ToListAsync(ct);
        return rows.Select(row => ClassroomAttendanceDtoMapper.Map(row.Attendance, session.StartsAtUtc, row.StudentName, row.StudentEmail)).ToArray();
    }
    public Task<ClassroomAttendanceDto> RegisterClassroomAttendanceAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid studentUserId, Guid actor, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => RegisterClassroomAttendanceCoreAsync(academyId, offeringId, sessionId, studentUserId, actor, ct), ct);

    private async Task<ClassroomAttendanceDto> RegisterClassroomAttendanceCoreAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid studentUserId, Guid actor, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status != ClassroomStatus.Open) throw new DomainException("attendance.classroom_not_open", "The classroom is not open.");
        var student = await db.Users.SingleOrDefaultAsync(x => x.Id == studentUserId && x.IsActive, ct) ?? throw new DomainException("attendance.student_not_found", "Student was not found.");
        var existing = await db.ClassroomAttendances.SingleOrDefaultAsync(x => x.ClassroomSessionId == sessionId && x.StudentUserId == studentUserId, ct);
        if (existing is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return ClassroomAttendanceDtoMapper.Map(existing, session.StartsAtUtc, student.DisplayName, student.Email);
        }
        // Manual registration must follow the exact same authorized window as self check-in.
        // Check the durable row first so a safe retry never consumes a second session.
        attendancePolicy.EnsureCanJoin(session, clock.UtcNow);
        var enrollment = await db.Enrollments.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.OfferingId == offeringId && x.StudentUserId == studentUserId, ct) ?? throw new DomainException("attendance.enrollment_not_found", "The student has no enrollment in this offering.");
        if (enrollment.Status != EnrollmentStatus.Active)
            throw new DomainException("learning.enrollment_not_active", "No cuenta con una matrícula aprobada para este grupo. Por favor, comuníquese con soporte.");
        var isFreeCourse = await db.CourseOfferings.AsNoTracking().Where(x => x.Id == offeringId).Select(x => x.Amount == 0m).SingleAsync(ct);
        if (!isFreeCourse && enrollment.AvailableSessions < 1)
            throw new DomainException("enrollment.no_available_sessions", "No cuenta con sesiones disponibles para este grupo. Por favor, comuníquese con soporte.");
        if (!isFreeCourse) enrollment.ConsumeSession();
        var attendance = ClassroomAttendance.Join(sessionId, studentUserId, clock.UtcNow);
        db.ClassroomAttendances.Add(attendance);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsAttendanceAlreadyJoined(exception))
        {
            // A request may be retried after the first transaction committed. The unique
            // attendance row is the idempotency boundary; return its durable representation.
            db.ChangeTracker.Clear();
            var persisted = await db.ClassroomAttendances.AsNoTracking().SingleOrDefaultAsync(x => x.ClassroomSessionId == sessionId && x.StudentUserId == studentUserId, ct);
            if (persisted is null) throw;
            if (transaction is not null) await transaction.CommitAsync(ct);
            return ClassroomAttendanceDtoMapper.Map(persisted, session.StartsAtUtc, student.DisplayName, student.Email);
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        return ClassroomAttendanceDtoMapper.Map(attendance, session.StartsAtUtc, student.DisplayName, student.Email, true);
    }
    public async Task<IReadOnlyCollection<ClassroomAssignmentDto>> ListClassroomAssignmentsAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct)
    {
        _ = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        var rows = await (from assignment in db.ClassroomAssignments.AsNoTracking() join puzzle in db.Puzzles.AsNoTracking() on assignment.PuzzleId equals puzzle.Id into puzzleRows from puzzle in puzzleRows.DefaultIfEmpty() where assignment.ClassroomSessionId == sessionId orderby assignment.DueAtUtc, assignment.PuzzleNameSnapshot select new { Assignment = assignment, Puzzle = puzzle }).ToListAsync(ct);
        var criteria = await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => rows.Select(row => row.Assignment.Id).Contains(x.ClassroomAssignmentId)).OrderBy(x => x.SortOrder).ToListAsync(ct);
        return rows.Select(row => AssignmentDto(row.Assignment, row.Puzzle?.Code ?? string.Empty, row.Puzzle?.Name ?? string.Empty, CriteriaFor(criteria, row.Assignment.Id))).ToArray();
    }
    public async Task<IReadOnlyCollection<ClassroomAssignmentAttemptResultDto>> ListClassroomAssignmentAttemptsAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid assignmentId, Guid actor, CancellationToken ct)
    {
        _ = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (!await db.ClassroomAssignments.AsNoTracking().AnyAsync(x => x.Id == assignmentId && x.ClassroomSessionId == sessionId, ct)) throw new DomainException("assignment.not_found", "Assignment was not found.");
        var rows = await (from attempt in db.ClassroomAssignmentAttempts.AsNoTracking()
                           join student in db.Users.AsNoTracking() on attempt.StudentUserId equals student.Id
                           where attempt.ClassroomAssignmentId == assignmentId
                           orderby student.DisplayName, attempt.AttemptNumber
                           select new { Attempt = attempt, student.DisplayName, student.Email }).ToListAsync(ct);
        var criteria = await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var scores = await db.ClassroomAssignmentAttemptRubricScores.AsNoTracking().Where(x => rows.Select(row => row.Attempt.Id).Contains(x.ClassroomAssignmentAttemptId)).ToListAsync(ct);
        return rows.Select(row => AttemptResultDto(row.Attempt, row.DisplayName, row.Email, criteria, scores)).ToArray();
    }
    public async Task<ClassroomAssignmentGradeSummaryDto> GetClassroomAssignmentGradeSummaryAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid assignmentId, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (!await db.ClassroomAssignments.AsNoTracking().AnyAsync(item => item.Id == assignmentId && item.ClassroomSessionId == session.Id, ct)) throw new DomainException("assignment.not_found", "Assignment was not found.");
        var studentIds = await db.Enrollments.AsNoTracking().Where(item => item.OfferingId == session.OfferingId && item.Status == EnrollmentStatus.Active).Select(item => item.StudentUserId).ToArrayAsync(ct);
        var attempts = await db.ClassroomAssignmentAttempts.AsNoTracking().Where(item => item.ClassroomAssignmentId == assignmentId && studentIds.Contains(item.StudentUserId)).ToArrayAsync(ct);
        var latest = attempts.GroupBy(item => item.StudentUserId).Select(group => group.OrderByDescending(item => item.SubmittedAtUtc).ThenByDescending(item => item.AttemptNumber).First()).ToArray();
        var scores = latest.Select(item => item.Score).ToArray();
        return new ClassroomAssignmentGradeSummaryDto(assignmentId, studentIds.Length, latest.Length, attempts.Where(item => item.IsCorrect).Select(item => item.StudentUserId).Distinct().Count(), scores.Length == 0 ? 0m : decimal.Round(scores.Average(), 2), scores.Length == 0 ? null : scores.Max(), scores.Length == 0 ? null : scores.Min());
    }
    public async Task<ClassroomAssignmentAttemptResultDto> UpdateClassroomAssignmentAttemptFeedbackAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid assignmentId, Guid attemptId, UpdateClassroomAssignmentAttemptFeedbackRequest request, Guid actor, CancellationToken ct)
    {
        _ = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (!await db.ClassroomAssignments.AsNoTracking().AnyAsync(x => x.Id == assignmentId && x.ClassroomSessionId == sessionId, ct)) throw new DomainException("assignment.not_found", "Assignment was not found.");
        var attempt = await db.ClassroomAssignmentAttempts.SingleOrDefaultAsync(x => x.Id == attemptId && x.ClassroomAssignmentId == assignmentId, ct) ?? throw new DomainException("assignment_attempt.not_found", "Assignment attempt was not found.");
        var feedbackChanged = !string.Equals(attempt.TeacherFeedback, (request.Feedback ?? string.Empty).Trim(), StringComparison.Ordinal);
        if (feedbackChanged) attempt.UpdateTeacherFeedback(request.Feedback, actor, clock.UtcNow);
        var criteria = await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).ToListAsync(ct);
        var rubricChanged = false;
        if (request.RubricScores is not null)
        {
            var requested = request.RubricScores.ToArray();
            if (criteria.Count == 0 || requested.Length != criteria.Count || requested.Select(x => x.CriterionId).Distinct().Count() != requested.Length || requested.Any(x => criteria.All(criterion => criterion.Id != x.CriterionId))) throw new DomainException("assignment_rubric_score.invalid_criteria", "Every assignment rubric criterion must be assessed exactly once.");
            var existing = await db.ClassroomAssignmentAttemptRubricScores.Where(x => x.ClassroomAssignmentAttemptId == attemptId).ToDictionaryAsync(x => x.ClassroomAssignmentRubricCriterionId, ct);
            foreach (var criterion in criteria)
            {
                var score = requested.Single(x => x.CriterionId == criterion.Id);
                if (score.Score > criterion.MaximumScore) throw new DomainException("assignment_rubric_score.exceeds_maximum", "The rubric score exceeds its maximum.");
                if (existing.TryGetValue(criterion.Id, out var assessment))
                {
                    if (assessment.Score != score.Score || !string.Equals(assessment.Feedback, (score.Feedback ?? string.Empty).Trim(), StringComparison.Ordinal)) { assessment.Update(score.Score, score.Feedback, actor, clock.UtcNow); rubricChanged = true; }
                }
                else { db.ClassroomAssignmentAttemptRubricScores.Add(ClassroomAssignmentAttemptRubricScore.Create(attempt.Id, criterion.Id, score.Score, score.Feedback, actor, clock.UtcNow)); rubricChanged = true; }
            }
            if (rubricChanged && attempt.Score != requested.Sum(x => x.Score)) attempt.UpdateScore(requested.Sum(x => x.Score));
        }
        if (feedbackChanged || rubricChanged)
        {
            if (!feedbackChanged) attempt.RecordReview(actor, clock.UtcNow);
            var notification = UserNotification.Create(attempt.StudentUserId, "classroom.review", "Tu ejercicio fue revisado", "La academia registró retroalimentación para tu intento.", "/academias", clock.UtcNow);
            db.UserNotifications.Add(notification); db.NotificationOutboxMessages.Add(NotificationOutboxMessage.Create(notification, clock.UtcNow));
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateConcurrencyException) { throw new DomainException("assignment_review.conflict", "The assignment review changed while it was being saved."); }
        }
        var student = await db.Users.AsNoTracking().SingleAsync(x => x.Id == attempt.StudentUserId, ct);
        var scores = await db.ClassroomAssignmentAttemptRubricScores.AsNoTracking().Where(x => x.ClassroomAssignmentAttemptId == attempt.Id).ToListAsync(ct);
        return AttemptResultDto(attempt, student.DisplayName, student.Email, criteria, scores);
    }
    public Task<ClassroomAssignmentDto> CreateClassroomAssignmentAsync(Guid academyId, Guid offeringId, Guid sessionId, CreateClassroomAssignmentRequest request, Guid actor, CancellationToken ct) =>
        RetrySqlDeadlockAsync(() => CreateClassroomAssignmentCoreAsync(academyId, offeringId, sessionId, request, actor, ct), ct);

    private async Task<ClassroomAssignmentDto> CreateClassroomAssignmentCoreAsync(Guid academyId, Guid offeringId, Guid sessionId, CreateClassroomAssignmentRequest request, Guid actor, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status is ClassroomStatus.Closed or ClassroomStatus.Cancelled) throw new DomainException("assignment.classroom_closed", "Assignments cannot be added to a closed classroom.");
        var puzzle = await db.Puzzles.SingleOrDefaultAsync(x => x.Id == request.PuzzleId && x.Status == Chess.Domain.Backoffice.PublicationStatus.Active, ct) ?? throw new DomainException("assignment.puzzle_not_found", "Puzzle was not found or is inactive.");
        if (request.DurationMinutes is < 1 or > 1440)
            throw new DomainException("assignment.duration_invalid", "The exercise duration must be between 1 and 1440 minutes.");
        var existing = await db.ClassroomAssignments.SingleOrDefaultAsync(x => x.ClassroomSessionId == sessionId && x.PuzzleId == request.PuzzleId, ct);
        if (existing is not null)
        {
            if (transaction is not null) await transaction.CommitAsync(ct);
            return AssignmentDto(existing, puzzle.Code, puzzle.Name, await RubricForAssignmentAsync(existing.Id, ct));
        }
        var startsAtUtc = session.Status == ClassroomStatus.Open
            ? clock.UtcNow.AddSeconds(2)
            : (session.StartsAtUtc > clock.UtcNow ? session.StartsAtUtc : clock.UtcNow.AddSeconds(2));
        var assignment = ClassroomAssignment.Create(sessionId, puzzle.Id, null, request.MaximumAttempts, request.CorrectScore, request.IncorrectScore, request.Instructions, puzzle.Code, puzzle.Name, puzzle.Hint, puzzle.InitialMove, puzzle.FinalMove, puzzle.SolutionMoves, puzzle.Fen, puzzle.Pgn, session.CurrentFen, session.CurrentPgn, session.PgnSelectedPath, session.BoardRevision, durationMinutes: request.DurationMinutes, startsAtUtc: startsAtUtc);
        db.ClassroomAssignments.Add(assignment);
        var criteria = BuildRubricCriteria(assignment, request.RubricCriteria);
        db.ClassroomAssignmentRubricCriteria.AddRange(criteria);
        var students = await db.Enrollments.AsNoTracking().Where(x => x.OfferingId == session.OfferingId && x.Status == EnrollmentStatus.Active).Select(x => new { x.Id, x.StudentUserId }).ToListAsync(ct);
        var notifications = students.Select(student => UserNotification.Create(student.StudentUserId, "classroom.assignment", "Nuevo ejercicio asignado", $"Tienes el ejercicio {puzzle.Name} disponible en tu aula.", $"/academias/aula/{student.Id}", clock.UtcNow)).ToArray();
        db.UserNotifications.AddRange(notifications);
        db.NotificationOutboxMessages.AddRange(notifications.Select(notification => NotificationOutboxMessage.Create(notification, clock.UtcNow)));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (IsDuplicateAssignment(exception))
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomAssignments.AsNoTracking().SingleAsync(x => x.ClassroomSessionId == sessionId && x.PuzzleId == request.PuzzleId, ct);
            if (transaction is not null) await transaction.CommitAsync(ct);
            return AssignmentDto(durable, puzzle.Code, puzzle.Name, await RubricForAssignmentAsync(durable.Id, ct));
        }
        if (transaction is not null) await transaction.CommitAsync(ct);
        await realtime.PublishAssignmentCreatedAsync(new ClassroomAssignmentCreatedDto(session.Id, assignment.Id, clock.UtcNow, assignment.StartsAtUtc, assignment.DueAtUtc, assignment.DurationMinutes), ct);
        return AssignmentDto(assignment, puzzle.Code, puzzle.Name, CriteriaFor(criteria, assignment.Id));
    }
    public async Task<ClassroomBoardDto> GetClassroomBoardAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct) { var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct); return BoardDto(session); }
    public async Task<IReadOnlyCollection<ClassroomMessageDto>> ListClassroomMessagesAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        return await MessageQuery(session.Id).ToArrayAsync(ct);
    }
    public async Task<ClassroomMessageDto> SendClassroomMessageAsync(Guid academyId, Guid offeringId, Guid sessionId, SendClassroomMessageRequest request, Guid actor, CancellationToken ct)
    {
        (Guid ClassroomSessionId, Guid MessageId, bool Created) persisted;
        try
        {
            persisted = await RetrySqlDeadlockAsync(() => SendClassroomMessageCoreAsync(academyId, offeringId, sessionId, request, actor, ct), ct);
        }
        catch (DbUpdateException exception) when (request.CommandId.HasValue && IsDuplicateMessageCommand(exception))
        {
            db.ChangeTracker.Clear();
            var durable = await db.ClassroomMessages.AsNoTracking().SingleOrDefaultAsync(message => message.ClassroomSessionId == sessionId && message.SenderUserId == actor && message.CommandId == request.CommandId, ct);
            if (durable is null) throw;
            persisted = (durable.ClassroomSessionId, durable.Id, false);
        }
        var result = await MessageQuery(persisted.ClassroomSessionId, persisted.MessageId).SingleAsync(ct);
        if (persisted.Created) await realtime.PublishMessageAsync(result, ct);
        return result;
    }

    private async Task<(Guid ClassroomSessionId, Guid MessageId, bool Created)> SendClassroomMessageCoreAsync(Guid academyId, Guid offeringId, Guid sessionId, SendClassroomMessageRequest request, Guid actor, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status != ClassroomStatus.Open) throw new DomainException("classroom_message.classroom_not_open", "The classroom must be open to send messages.");
        messageModeration.EnsureAllowed(request.Body);
        if (request.CommandId is Guid commandId)
        {
            var existing = await db.ClassroomMessages.AsNoTracking().SingleOrDefaultAsync(message => message.ClassroomSessionId == session.Id && message.SenderUserId == actor && message.CommandId == commandId, ct);
            if (existing is not null)
            {
                if (transaction is not null) await transaction.CommitAsync(ct);
                return (existing.ClassroomSessionId, existing.Id, false);
            }
        }
        var message = ClassroomMessage.Create(session.Id, actor, request.Body, clock.UtcNow, request.CommandId, request.AttachmentKey, request.AttachmentFileName, request.AttachmentContentType);
        db.ClassroomMessages.Add(message);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return (session.Id, message.Id, true);
    }
    public async Task<ClassroomBoardDto> MakeClassroomBoardMoveAsync(Guid academyId, Guid offeringId, Guid sessionId, MakeClassroomBoardMoveRequest request, Guid actor, CancellationToken ct) { var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct); if (session.Status != ClassroomStatus.Open) throw new DomainException("classroom.board_not_open", "The classroom must be open to move the board."); if (session.CurrentPgn is not null && !string.Equals(session.PgnSelectedPath, rulesEngine.LoadPgn(session.CurrentPgn, session.PgnInitialFen).SelectedPath, StringComparison.Ordinal)) throw new DomainException("classroom.pgn_branch_move_requires_tree", "La continuación de una variante debe guardarse como árbol PGN."); var move = rulesEngine.ApplyMove(session.CurrentFen, request.From, request.To, request.Promotion); session.ApplyBoardMove(request.ExpectedRevision, move.FenAfter, request.From, request.To, move.San); try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); } var board = BoardDto(session); await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct); return board; }
    public async Task<ClassroomBoardDto> LoadClassroomBoardFenAsync(Guid academyId, Guid offeringId, Guid sessionId, LoadClassroomBoardFenRequest request, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status != ClassroomStatus.Open) throw new DomainException("classroom.board_not_open", "The classroom must be open to load a FEN position.");
        var normalizedFen = ClassroomFen.Normalize(request.Fen);
        if (!rulesEngine.IsValidFen(normalizedFen)) throw new DomainException("classroom.invalid_fen", "El FEN no representa una posición de ajedrez válida.");
        session.LoadBoardFen(request.ExpectedRevision, normalizedFen);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = BoardDto(session);
        await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct);
        return board;
    }
    public async Task<ClassroomBoardDto> LoadClassroomBoardPgnAsync(Guid academyId, Guid offeringId, Guid sessionId, LoadClassroomBoardPgnRequest request, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status != ClassroomStatus.Open) throw new DomainException("classroom.board_not_open", "The classroom must be open to load a PGN.");
        if (await db.ClassroomRecordings.AsNoTracking().AnyAsync(item => item.ClassroomSessionId == session.Id && item.Status == ClassroomRecordingStatus.Recording, ct))
            throw new DomainException("classroom.pgn_recording_active", "Primero debe detener la grabación.");
        var parsed = rulesEngine.LoadPgn(request.Pgn);
        var selectedPath = request.SelectedPath?.Trim() ?? parsed.SelectedPath ?? "root";
        var selectedNode = parsed.Nodes?.SingleOrDefault(item => item.Path == selectedPath) ?? throw new DomainException("classroom.invalid_pgn_node", "La jugada seleccionada no existe.");
        session.LoadBoardPgn(request.ExpectedRevision, parsed.Pgn, parsed.InitialFen, selectedNode.Fen, selectedPath, parsed.MainlineMoves.Count, parsed.VariationCount);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = BoardDto(session);
        await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct);
        return board;
    }
    public async Task<ClassroomBoardDto> SelectClassroomBoardPgnNodeAsync(Guid academyId, Guid offeringId, Guid sessionId, SelectClassroomBoardPgnNodeRequest request, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct);
        if (session.Status != ClassroomStatus.Open || string.IsNullOrWhiteSpace(session.CurrentPgn)) throw new DomainException("classroom.board_not_open", "The classroom PGN is not available.");
        var parsed = rulesEngine.LoadPgn(session.CurrentPgn, session.PgnInitialFen);
        var node = parsed.Nodes?.SingleOrDefault(item => item.Path == request.NodePath.Trim()) ?? throw new DomainException("classroom.invalid_pgn_node", "La jugada seleccionada no existe.");
        session.SelectBoardPgnNode(request.ExpectedRevision, node.Path, node.Fen);
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.board_conflict", "The classroom board has changed."); }
        var board = BoardDto(session); await realtime.PublishBoardUpdatedAsync(board, clock.UtcNow, ct); return board;
    }
    private static ClassroomBoardDto BoardDto(ClassroomSession session) => new(session.Id, session.CurrentFen, session.BoardRevision, session.LastMoveFrom, session.LastMoveTo, session.CurrentPgn, session.PgnInitialFen, session.PgnMainlineMoveCount, session.PgnVariationCount, session.PgnSelectedPath);
    public async Task<ClassroomBoardAnnotationsDto> GetClassroomBoardAnnotationsAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct) => await AnnotationsAsync(await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct), ct);
    public async Task<ClassroomBoardAnnotationsDto> CreateClassroomBoardAnnotationAsync(Guid academyId, Guid offeringId, Guid sessionId, CreateClassroomBoardAnnotationRequest request, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct); EnsureBoardOpen(session);
        var candidate = ClassroomBoardAnnotation.Create(session.Id, actor, request.Kind, request.FromSquare, request.ToSquare, request.Color, clock.UtcNow);
        var existing = await db.ClassroomBoardAnnotations.Where(x => x.ClassroomSessionId == session.Id && x.Kind == candidate.Kind && x.FromSquare == candidate.FromSquare && x.ToSquare == candidate.ToSquare).ToListAsync(ct);
        session.ApplyAnnotationChange(request.ExpectedRevision);
        if (existing.Count > 0) db.ClassroomBoardAnnotations.RemoveRange(existing);
        if (!existing.Any(x => x.Color == candidate.Color)) db.ClassroomBoardAnnotations.Add(candidate);
        return await SaveAndPublishAnnotationsAsync(session, ct);
    }
    public async Task<ClassroomBoardAnnotationsDto> DeleteClassroomBoardAnnotationAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid annotationId, long expectedRevision, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct); EnsureBoardOpen(session);
        var annotation = await db.ClassroomBoardAnnotations.SingleOrDefaultAsync(x => x.Id == annotationId && x.ClassroomSessionId == session.Id, ct) ?? throw new DomainException("classroom.annotation_not_found", "The classroom annotation was not found.");
        session.ApplyAnnotationChange(expectedRevision); db.ClassroomBoardAnnotations.Remove(annotation); return await SaveAndPublishAnnotationsAsync(session, ct);
    }
    public async Task<ClassroomBoardAnnotationsDto> ClearClassroomBoardAnnotationsAsync(Guid academyId, Guid offeringId, Guid sessionId, long expectedRevision, Guid actor, CancellationToken ct)
    {
        var session = await EnsureClassroomSessionAsync(academyId, offeringId, sessionId, actor, ct); EnsureBoardOpen(session); session.ApplyAnnotationChange(expectedRevision);
        db.ClassroomBoardAnnotations.RemoveRange(await db.ClassroomBoardAnnotations.Where(x => x.ClassroomSessionId == session.Id && x.Color != "gold").ToListAsync(ct)); return await SaveAndPublishAnnotationsAsync(session, ct);
    }

    private static void EnsureSessionWithinOffering(CourseOffering offering, DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc)
    {
        if (endsAtUtc <= startsAtUtc)
            throw new DomainException("classroom.invalid_dates", "The classroom end time must be later than its start time.");
        if (startsAtUtc < offering.StartsAtUtc || endsAtUtc > offering.EndsAtUtc)
            throw new DomainException("classroom.outside_offering_period", "The classroom session must be within the offering period.");
    }

    private async Task EnsureSessionCapacityAsync(CourseOffering offering, int requestedSessions, CancellationToken ct)
    {
        var scheduledSessions = await db.ClassroomSessions.CountAsync(
            session => session.OfferingId == offering.Id && session.Status != ClassroomStatus.Cancelled,
            ct);
        if (scheduledSessions + requestedSessions > offering.SessionCount)
            throw new DomainException("classroom.session_limit", "The offering cannot schedule more classroom sessions than its configured session count.");
    }

    private async Task<AcademyDetailDto> DetailAsync(Academy academy, CancellationToken ct)
    {
        var contact = await db.AcademyContacts.AsNoTracking().SingleOrDefaultAsync(x => x.AcademyId == academy.Id && x.IsPrimary, ct);
        var payment = await db.AcademyPaymentProfiles.AsNoTracking().SingleOrDefaultAsync(x => x.AcademyId == academy.Id, ct);
        var owner = await db.Users.AsNoTracking().Where(item => item.Id == academy.OwnerUserId)
            .Select(item => new AcademyOwnerDto(item.Id, item.DisplayName, item.UserName)).SingleOrDefaultAsync(ct);
        // Legacy ACAAcademia resolves ADMContacto(1) by active situation. It does
        // not require an additional preferred marker for the global contact.
        var systemContact = await db.AdministrativeContacts.AsNoTracking()
            .Where(item => item.IsActive)
            .OrderBy(item => item.CreatedAtUtc)
            .ThenBy(item => item.Id)
            .Select(item => new { item.FirstName, item.LastName, item.MobilePhone, item.Email })
            .FirstOrDefaultAsync(ct);
        return new AcademyDetailDto(academy.Id, academy.Code, academy.Name, academy.Description, academy.CountryId, academy.PublicWebsiteUrl, academy.MobilePhone, academy.ContactEmail, academy.ContactPhone, academy.PublicLogoPath, academy.PublicBannerPath, academy.CreatedAtUtc, contact is null ? null : new AcademyContactDto(contact.Id, contact.FirstName, contact.LastName, contact.MobilePhone, contact.Email, contact.IsPrimary), payment is null ? new AcademyPaymentProfileDto(string.Empty, string.Empty, string.Empty, string.Empty) : new AcademyPaymentProfileDto(Unprotect(payment.AccountHolder), Unprotect(payment.AccountNumber), Unprotect(payment.InterbankCode), Unprotect(payment.BinanceWallet)), academy.Revision, academy.IsActive, systemContact is null ? null : new AcademySystemContactDto($"{systemContact.FirstName} {systemContact.LastName}".Trim(), systemContact.MobilePhone, systemContact.Email), owner);
    }
    private async Task<IReadOnlyCollection<ClassroomAssignmentRubricCriterionDto>> RubricForAssignmentAsync(Guid assignmentId, CancellationToken ct) => CriteriaFor(await db.ClassroomAssignmentRubricCriteria.AsNoTracking().Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).ToListAsync(ct), assignmentId);
    private static ClassroomAssignmentRubricCriterionDto[] CriteriaFor(IEnumerable<ClassroomAssignmentRubricCriterion> criteria, Guid assignmentId) => criteria.Where(x => x.ClassroomAssignmentId == assignmentId).OrderBy(x => x.SortOrder).Select(x => new ClassroomAssignmentRubricCriterionDto(x.Id, x.Name, x.Description, x.MaximumScore, x.SortOrder)).ToArray();
    private static ClassroomAssignmentDto AssignmentDto(ClassroomAssignment assignment, string puzzleCode, string puzzleName, IReadOnlyCollection<ClassroomAssignmentRubricCriterionDto> criteria) => new(assignment.Id, assignment.ClassroomSessionId, assignment.PuzzleId, SnapshotOrCurrent(assignment.PuzzleCodeSnapshot, puzzleCode), SnapshotOrCurrent(assignment.PuzzleNameSnapshot, puzzleName), assignment.DueAtUtc, assignment.MaximumAttempts, assignment.CorrectScore, assignment.IncorrectScore, assignment.Instructions, criteria, assignment.Source, assignment.PuzzleFenSnapshot, assignment.PuzzlePgnSnapshot, assignment.BoardFenSnapshot, assignment.BoardPgnSnapshot, assignment.BoardPgnSelectedPathSnapshot, assignment.BoardRevisionSnapshot, assignment.StartsAtUtc, assignment.DurationMinutes);
    private static string SnapshotOrCurrent(string snapshot, string current) => string.IsNullOrWhiteSpace(snapshot) ? current : snapshot;
    private static ClassroomAssignmentRubricCriterion[] BuildRubricCriteria(ClassroomAssignment assignment, IReadOnlyCollection<ClassroomAssignmentRubricCriterionRequest>? requestCriteria)
    {
        var requested = requestCriteria?.ToArray() ?? [];
        if (requested.Length == 0) return [];
        if (requested.Length > 10) throw new DomainException("assignment_rubric.too_many_criteria", "An assignment can have at most 10 rubric criteria.");
        var criteria = requested.Select((item, index) => ClassroomAssignmentRubricCriterion.Create(assignment.Id, item.Name, item.Description, item.MaximumScore, index + 1)).ToArray();
        if (criteria.Sum(x => x.MaximumScore) != assignment.CorrectScore) throw new DomainException("assignment_rubric.score_mismatch", "The rubric total must match the correct-answer score.");
        return criteria;
    }
    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await action(); }
            catch (Exception exception) when (db.Database.IsSqlServer() && attempt < maximumAttempts && IsSqlDeadlock(exception))
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }
    }
    private static bool IsSqlDeadlock(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException { Number: 1205 }) return true;
        }
        return false;
    }
    private static bool IsDuplicateAssignment(DbUpdateException exception) => exception.InnerException?.Message.Contains("IX_ClassroomAssignments_ClassroomSessionId_PuzzleId", StringComparison.OrdinalIgnoreCase) == true;
    private static bool IsAttendanceAlreadyJoined(DbUpdateException exception) => exception.InnerException?.Message.Contains("IX_ClassroomAttendances_ClassroomSessionId_StudentUserId", StringComparison.OrdinalIgnoreCase) == true;
    private static bool IsDuplicateMessageCommand(DbUpdateException exception) => exception.InnerException?.Message.Contains("IX_ClassroomMessages_ClassroomSessionId_SenderUserId_CommandId", StringComparison.OrdinalIgnoreCase) == true;
    private static ClassroomAssignmentAttemptResultDto AttemptResultDto(ClassroomAssignmentAttempt attempt, string studentName, string studentEmail, IReadOnlyCollection<ClassroomAssignmentRubricCriterion> criteria, IReadOnlyCollection<ClassroomAssignmentAttemptRubricScore> scores)
    {
        var rubric = criteria.Select(criterion => { var score = scores.SingleOrDefault(x => x.ClassroomAssignmentAttemptId == attempt.Id && x.ClassroomAssignmentRubricCriterionId == criterion.Id); return new ClassroomAssignmentAttemptRubricScoreDto(criterion.Id, criterion.Name, criterion.Description, criterion.MaximumScore, score?.Score ?? 0m, score?.Feedback ?? string.Empty, score?.UpdatedAtUtc); }).ToArray();
        return new ClassroomAssignmentAttemptResultDto(attempt.Id, attempt.ClassroomAssignmentId, studentName, studentEmail, attempt.AttemptNumber, attempt.Answer, attempt.IsCorrect, attempt.Score, attempt.TeacherFeedback, attempt.FeedbackUpdatedAtUtc, attempt.SubmittedAtUtc, rubric);
    }
    private async Task EnsureCountryAsync(Guid? countryId, CancellationToken ct) { if (countryId.HasValue && !await db.ReferenceCountries.AnyAsync(x => x.Id == countryId.Value && x.IsActive, ct)) throw new DomainException("academy.country_not_found", "Country was not found."); }
    private string Protect(string? value) => string.IsNullOrWhiteSpace(value) ? string.Empty : fieldProtector.Protect(value.Trim());
    private string Unprotect(string value) => string.IsNullOrEmpty(value) ? string.Empty : fieldProtector.Unprotect(value);
    private async Task<string> NextAcademyCodeAsync(CancellationToken ct)
    {
        var used = (await db.Academies.AsNoTracking().Select(x => x.Code).ToListAsync(ct)).Where(x => int.TryParse(x, out _)).Select(int.Parse).ToHashSet();
        for (var value = 1; value <= 999999; value++) if (!used.Contains(value)) return value.ToString("D6", CultureInfo.InvariantCulture);
        throw new DomainException("academy.code_exhausted", "No academy codes are available.");
    }
    private async Task<string> NextCourseCodeAsync(Guid academyId, CancellationToken ct)
    {
        var used = (await db.AcademyCourses.AsNoTracking().Where(x => x.AcademyId == academyId).Select(x => x.Code).ToListAsync(ct))
            .Where(x => int.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            .Select(x => int.Parse(x, CultureInfo.InvariantCulture))
            .ToHashSet();
        for (var value = 1; value <= 999999; value++) if (!used.Contains(value)) return value.ToString("D6", CultureInfo.InvariantCulture);
        throw new DomainException("course.code_exhausted", "No course codes are available for this academy.");
    }
    private async Task<Academy> OwnedAcademyAsync(Guid academyId, Guid actor, CancellationToken ct)
    {
        var academy = await db.Academies.SingleOrDefaultAsync(x => x.Id == academyId, ct)
            ?? throw new DomainException("academy.not_found", "Academy was not found.");
        await academyAccess.EnsureCanManageAcademyAsync(academyId, actor, ct);
        return academy;
    }
    private Task<bool> CourseContainsActivityAsync(Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, CancellationToken ct) =>
        (from module in db.CourseModules.AsNoTracking()
         join category in db.CourseCategories.AsNoTracking() on module.Id equals category.ModuleId
         join activity in db.CourseActivities.AsNoTracking() on category.Id equals activity.CategoryId
         where module.Id == moduleId && module.CourseId == courseId && category.Id == categoryId && activity.Id == activityId
         select activity.Id).AnyAsync(ct);
    private async Task<CourseSheet> EnsureSheetAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid activityId, Guid sheetId, Guid actor, CancellationToken ct)
    {
        await EnsureCourseAsync(academyId, courseId, actor, ct);
        if (!await CourseContainsActivityAsync(courseId, moduleId, categoryId, activityId, ct)) throw new DomainException("course_activity.not_found", "Activity was not found.");
        return await db.CourseSheets.SingleOrDefaultAsync(x => x.Id == sheetId && x.ActivityId == activityId, ct) ?? throw new DomainException("course_sheet.not_found", "Sheet was not found.");
    }
    private async Task RemoveSheetDependentsAsync(Guid[] sheetIds, CancellationToken ct)
    {
        if (sheetIds.Length == 0) return;
        var results = await db.CourseSheetResults.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        var resultIds = results.Select(x => x.Id).ToArray();
        var responses = await db.CourseSheetResponses.Where(x => resultIds.Contains(x.CourseSheetResultId)).ToListAsync(ct);
        var options = await db.CourseSheetOptions.Where(x => sheetIds.Contains(x.CourseSheetId)).ToListAsync(ct);
        db.CourseSheetResponses.RemoveRange(responses);
        db.CourseSheetResults.RemoveRange(results);
        db.CourseSheetOptions.RemoveRange(options);
    }
    private static CourseModuleDto ModuleDto(CourseModule item) => new(item.Id, item.CourseId, item.Name, item.CategoryName, item.ActivityName, item.SortOrder, item.IsVisible);
    private static CourseCategoryDto CategoryDto(CourseCategory item) => new(item.Id, item.Name, item.Description, item.SortOrder, item.IsVisible, Array.Empty<CourseActivityDto>());
    private static CourseActivityDto ActivityDto(CourseActivity item, IReadOnlyCollection<CourseSheetDto>? sheets = null) => new(item.Id, item.Name, item.Description, item.ActivityType, item.EstimatedMinutes, item.MaximumQuestions, item.SortOrder, item.IsVisible, sheets ?? Array.Empty<CourseSheetDto>());
    private async Task PublishCourseVisibilityAsync(Guid courseId, Guid activityId, bool isVisible, CancellationToken ct)
    {
        var changedAt = clock.UtcNow;
        var sessionIds = await (from classroom in db.ClassroomSessions.AsNoTracking()
                                join offering in db.CourseOfferings.AsNoTracking() on classroom.OfferingId equals offering.Id
                                where offering.CourseId == courseId && classroom.Status == ClassroomStatus.Open
                                select classroom.Id).ToArrayAsync(ct);
        foreach (var classroomSessionId in sessionIds)
            await realtime.PublishCourseActivityVisibilityUpdatedAsync(new CourseActivityVisibilityChangedDto(classroomSessionId, courseId, activityId, isVisible, changedAt), ct);
    }
    private static CourseSheetOptionDto OptionDto(CourseSheetOption item) => new(item.Id, item.Name, item.Description, item.IsCorrect, item.SortOrder);
    private static CourseSheetDto SheetDto(CourseSheet item, int timeLimitMinutes, IEnumerable<CourseSheetOption> options) => new(item.Id, item.Name, item.Description, item.Text1, item.Score, item.SortOrder, false, CourseSheetQuestionTypes.Code(item.QuestionType), timeLimitMinutes, options.OrderBy(x => x.SortOrder).Select(OptionDto).ToArray());
    private async Task<CourseSheetDto> SheetDtoAsync(CourseSheet item, CancellationToken ct)
    {
        var activity = await db.CourseActivities.AsNoTracking().SingleAsync(x => x.Id == item.ActivityId, ct);
        var options = await db.CourseSheetOptions.AsNoTracking().Where(x => x.CourseSheetId == item.Id).OrderBy(x => x.SortOrder).ToListAsync(ct);
        return SheetDto(item, activity.EstimatedMinutes, options);
    }
    private async Task<IReadOnlyCollection<CourseSheetDto>> MapSheetsAsync(IEnumerable<CourseSheet> sheets, CancellationToken ct)
    {
        var rows = sheets.ToArray();
        if (rows.Length == 0) return [];
        var activity = await db.CourseActivities.AsNoTracking().SingleAsync(x => x.Id == rows[0].ActivityId, ct);
        var ids = rows.Select(x => x.Id).ToArray();
        var options = await db.CourseSheetOptions.AsNoTracking().Where(x => ids.Contains(x.CourseSheetId)).ToListAsync(ct);
        return rows.Select(sheet => SheetDto(sheet, activity.EstimatedMinutes, options.Where(x => x.CourseSheetId == sheet.Id))).ToArray();
    }
    private Task TemporarilyClearModuleOrderAsync(Guid courseId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseModules.Where(x => x.CourseId == courseId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;
    private async Task PersistModuleOrderAsync(Guid courseId, List<CourseModule> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearModuleOrderAsync(courseId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].Update(ordered[index].Name, index + 1, ordered[index].Description);
            db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    private Task TemporarilyClearCategoryOrderAsync(Guid moduleId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseCategories.Where(x => x.ModuleId == moduleId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;
    private async Task PersistCategoryOrderAsync(Guid moduleId, List<CourseCategory> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearCategoryOrderAsync(moduleId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            ordered[index].Update(ordered[index].Name, ordered[index].Description, index + 1);
            db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    private Task TemporarilyClearSheetOrderAsync(Guid activityId, CancellationToken ct) => db.Database.IsRelational() ? db.CourseSheets.Where(x => x.ActivityId == activityId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct) : Task.CompletedTask;
    private async Task PersistSheetOrderAsync(Guid activityId, List<CourseSheet> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearSheetOrderAsync(activityId, ct);
        for (var index = 0; index < ordered.Count; index++) { ordered[index].SetSortOrder(index + 1); db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true; }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    private Task TemporarilyClearOptionOrderAsync(Guid sheetId, CancellationToken ct) => db.Database.IsRelational() ? db.CourseSheetOptions.Where(x => x.CourseSheetId == sheetId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct) : Task.CompletedTask;
    private async Task PersistOptionOrderAsync(Guid sheetId, List<CourseSheetOption> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearOptionOrderAsync(sheetId, ct);
        for (var index = 0; index < ordered.Count; index++) { ordered[index].SetSortOrder(index + 1); db.Entry(ordered[index]).Property(x => x.SortOrder).IsModified = true; }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    private Task TemporarilyClearActivityOrderAsync(Guid categoryId, CancellationToken ct) =>
        db.Database.IsRelational()
            ? db.CourseActivities.Where(x => x.CategoryId == categoryId).ExecuteUpdateAsync(updates => updates.SetProperty(x => x.SortOrder, x => -x.SortOrder), ct)
            : Task.CompletedTask;
    private async Task PersistActivityOrderAsync(Guid categoryId, List<CourseActivity> ordered, CancellationToken ct, bool createTransaction = true)
    {
        await using var transaction = createTransaction && db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(ct) : null;
        await TemporarilyClearActivityOrderAsync(categoryId, ct);
        for (var index = 0; index < ordered.Count; index++)
        {
            var activity = ordered[index];
            activity.Update(activity.Name, activity.Description, activity.ActivityType, activity.EstimatedMinutes, activity.MaximumQuestions, index + 1);
            db.Entry(activity).Property(x => x.SortOrder).IsModified = true;
        }
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
    }
    private async Task EnsureCourseAsync(Guid academyId, Guid courseId, Guid actor, CancellationToken ct) { await EnsureOwnerAsync(academyId, actor, ct); if (!await db.AcademyCourses.AnyAsync(x => x.Id == courseId && x.AcademyId == academyId, ct)) throw new DomainException("course.not_found", "Course was not found."); }
    private async Task EnsureModuleAsync(Guid academyId, Guid courseId, Guid moduleId, Guid actor, CancellationToken ct) { await EnsureCourseAsync(academyId, courseId, actor, ct); if (!await db.CourseModules.AnyAsync(x => x.Id == moduleId && x.CourseId == courseId, ct)) throw new DomainException("course_module.not_found", "Module was not found."); }
    private async Task EnsureCategoryAsync(Guid academyId, Guid courseId, Guid moduleId, Guid categoryId, Guid actor, CancellationToken ct) { await EnsureModuleAsync(academyId, courseId, moduleId, actor, ct); if (!await db.CourseCategories.AnyAsync(x => x.Id == categoryId && x.ModuleId == moduleId, ct)) throw new DomainException("course_category.not_found", "Category was not found."); }
    private async Task<CourseOffering> EnsureOfferingAsync(Guid academyId, Guid offeringId, Guid actor, CancellationToken ct) { await EnsureOwnerAsync(academyId, actor, ct); return await db.CourseOfferings.SingleOrDefaultAsync(x => x.Id == offeringId && x.AcademyId == academyId, ct) ?? throw new DomainException("offering.not_found", "Course offering was not found."); }
    private async Task<ClassroomSession> EnsureClassroomSessionAsync(Guid academyId, Guid offeringId, Guid sessionId, Guid actor, CancellationToken ct) { _ = await EnsureOfferingAsync(academyId, offeringId, actor, ct); return await db.ClassroomSessions.SingleOrDefaultAsync(x => x.Id == sessionId && x.AcademyId == academyId && x.OfferingId == offeringId, ct) ?? throw new DomainException("classroom.not_found", "Classroom session was not found."); }
    private static void EnsureBoardOpen(ClassroomSession session) { if (session.Status != ClassroomStatus.Open) throw new DomainException("classroom.board_not_open", "The classroom must be open to annotate the board."); }
    private async Task<ClassroomBoardAnnotationsDto> SaveAndPublishAnnotationsAsync(ClassroomSession session, CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); } catch (DbUpdateConcurrencyException) { throw new DomainException("classroom.annotation_conflict", "The classroom board annotations have changed."); }
        var result = await AnnotationsAsync(session, ct); await realtime.PublishBoardAnnotationsUpdatedAsync(result, clock.UtcNow, ct); return result;
    }
    private async Task<ClassroomBoardAnnotationsDto> AnnotationsAsync(ClassroomSession session, CancellationToken ct)
    {
        var annotations = await db.ClassroomBoardAnnotations.AsNoTracking().Where(x => x.ClassroomSessionId == session.Id).OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id).Select(x => new ClassroomBoardAnnotationDto(x.Id, x.Kind.ToString(), x.FromSquare, x.ToSquare, x.Color, x.AuthorUserId, x.CreatedAtUtc)).ToArrayAsync(ct);
        return new ClassroomBoardAnnotationsDto(session.Id, session.AnnotationRevision, annotations);
    }
    private IQueryable<ClassroomMessageDto> MessageQuery(Guid sessionId, Guid? messageId = null) =>
        from message in db.ClassroomMessages.AsNoTracking()
        join sender in db.Users.AsNoTracking() on message.SenderUserId equals sender.Id
        where message.ClassroomSessionId == sessionId && message.SentAtUtc >= messageModeration.RetainedSince(clock.UtcNow) && (!messageId.HasValue || message.Id == messageId.Value)
        orderby message.SentAtUtc, message.Id
        select new ClassroomMessageDto(message.Id, message.ClassroomSessionId, message.SenderUserId, sender.DisplayName, message.Body, message.SentAtUtc, message.AttachmentKey, message.AttachmentFileName, message.AttachmentContentType);
    private async Task EnsureTeacherInAcademyAsync(Guid academyId, Guid teacherUserId, CancellationToken ct)
    {
        var academy = await db.Academies.AsNoTracking().SingleOrDefaultAsync(x => x.Id == academyId, ct)
            ?? throw new DomainException("academy.not_found", "Academy was not found.");
        _ = await db.Users.SingleOrDefaultAsync(x => x.Id == teacherUserId && x.IsActive, ct)
            ?? throw new DomainException("offering.teacher_not_found", "Teacher was not found or is inactive.");
        if (teacherUserId == academy.OwnerUserId)
        {
            await EnsureTeacherRoleAsync(teacherUserId, ct);
            return;
        }

        var membership = await db.AcademyMemberships.SingleOrDefaultAsync(x => x.AcademyId == academyId && x.UserId == teacherUserId, ct);
        if (membership is { IsTeacher: true, LeftAtUtc: null })
        {
            await EnsureTeacherRoleAsync(teacherUserId, ct);
            return;
        }

        // Compatibilidad: los docentes globales existentes se registran en la academia
        // cuando reciben su primera asignación. Los usuarios generales se agregan desde Docentes.
        if (!await db.UserRoles.AnyAsync(x => x.UserId == teacherUserId && x.Role == SystemRole.Teacher, ct))
            throw new DomainException("offering.academy_teacher_required", "The assigned user must first be added as a teacher of this academy.");
        if (membership is null)
        {
            membership = AcademyMembership.Join(academyId, teacherUserId, clock.UtcNow);
            db.AcademyMemberships.Add(membership);
        }
        membership.AssignTeacher(clock.UtcNow);
        await EnsureTeacherRoleAsync(teacherUserId, ct);
    }
    private async Task EnsureTeacherRoleAsync(Guid teacherUserId, CancellationToken ct)
    {
        if (!await db.UserRoles.AnyAsync(x => x.UserId == teacherUserId && x.Role == SystemRole.Teacher, ct))
            db.UserRoles.Add(UserRoleAssignment.Create(teacherUserId, SystemRole.Teacher, clock.UtcNow));
    }
    private async Task EnsureOwnerAsync(Guid academyId, Guid actor, CancellationToken ct) { _ = await OwnedAcademyAsync(academyId, actor, ct); }
    private sealed record AcademyTournamentRow(Tournament Tournament, int RegisteredPlayers, int RoundCount, int GameCount, Guid AcademyId);
    private IQueryable<AcademyTournamentRow> AcademyTournamentQuery(Guid academyId, Guid? tournamentId = null) =>
        from assignment in db.AcademyTournamentAssignments.AsNoTracking()
        join tournament in db.Tournaments.AsNoTracking() on assignment.TournamentId equals tournament.Id
        where assignment.AcademyId == academyId && (!tournamentId.HasValue || tournament.Id == tournamentId.Value)
        select new AcademyTournamentRow(tournament,
            db.TournamentParticipants.Count(participant => participant.TournamentId == tournament.Id && participant.Status == PublicationStatus.Active),
            db.TournamentRounds.Count(round => round.TournamentId == tournament.Id),
            db.TournamentPairings.Count(pairing => pairing.TournamentId == tournament.Id && pairing.GameId != null),
            assignment.AcademyId);
    private static AcademyTournamentDto MapTournament(AcademyTournamentRow row) => new(row.Tournament.Id, row.AcademyId, row.Tournament.Code, row.Tournament.Name, row.Tournament.Type, row.Tournament.GameMode, row.Tournament.Variant, row.Tournament.InitialFen, row.Tournament.InitialSeconds, row.Tournament.IncrementSeconds, row.Tournament.Rounds, row.Tournament.MinimumRating, row.Tournament.MaximumRating, row.Tournament.MinimumPlayers, row.Tournament.MaximumPlayers, row.Tournament.Status.ToString(), row.Tournament.Visibility, row.Tournament.StartsAtUtc, row.Tournament.EndsAtUtc, row.RegisteredPlayers, row.RoundCount, row.GameCount, row.Tournament.MinimumGames, row.Tournament.MinimumStreak, row.Tournament.StreakIncrement, row.Tournament.MaximumStreak);
    private static AcademyDto Map(Academy academy, AcademyOwnerDto? owner = null) => new(academy.Id, academy.Code, academy.Name, academy.Description, academy.CountryId, academy.PublicWebsiteUrl, academy.MobilePhone, academy.ContactEmail, academy.ContactPhone, academy.PublicLogoPath, academy.PublicBannerPath, academy.IsActive, owner);
    private static UserNotificationDto ToNotificationDto(UserNotification notification) => new(notification.Id, notification.Type, notification.Title, notification.Body, notification.PublicTargetPath, notification.CreatedAtUtc, notification.ReadAtUtc);
    private static CourseDto Map(AcademyCourse course) => new(course.Id, course.AcademyId, course.Code, course.Name, course.Description, course.IsActive);
    private static void EnsureSchedule(string? schedule)
    {
        if (schedule?.Trim().Length > 500) throw new DomainException("offering.schedule_too_long", "Schedule cannot exceed 500 characters.");
    }
    private static CourseOfferingDto Map(CourseOffering offering, string sessionState = "Inactive") => new(offering.Id, offering.AcademyId, offering.CourseId, offering.TeacherUserId, offering.Name, offering.Description, offering.StartsAtUtc, offering.EndsAtUtc, offering.Amount, offering.SessionCount, offering.Capacity, offering.Schedule, offering.Status.ToString(), offering.IsPublic, offering.PaymentMode.ToString(), offering.PaymentFrequency, offering.PaymentFrequencyUnit?.ToString(), offering.MeetingLink, sessionState, offering.ClassroomMode.ToString(), offering.ClassroomAvailableFromUtc);
    private static OfferingPaymentMode ParsePaymentMode(string? value) => Enum.TryParse<OfferingPaymentMode>(value, true, out var mode) ? mode : throw new DomainException("offering.invalid_payment_mode", "The payment mode is invalid.");
    private static PaymentFrequencyUnit? ParsePaymentFrequencyUnit(string? value) => string.IsNullOrWhiteSpace(value) ? null : Enum.TryParse<PaymentFrequencyUnit>(value, true, out var unit) ? unit : throw new DomainException("offering.invalid_payment_frequency_unit", "The payment frequency unit is invalid.");
    private ClassroomSessionDto Map(ClassroomSession session) => new(session.Id, session.AcademyId, session.OfferingId, session.StartsAtUtc, session.EndsAtUtc, session.Status.ToString(), session.PublicMeetingUrl(jitsi.Value.Domain) ?? string.Empty);
}
