using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Competition;
using Chess.Application.Games;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Chess.Infrastructure.Persistence;

internal sealed class BackofficeModulesService(ChessDbContext db, IClock clock, IChessRulesEngine rulesEngine) : IBackofficeModulesService
{
    private const string InitialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
    public async Task<IReadOnlyCollection<BackofficeModuleItemDto>> ListAsync(CancellationToken ct)
    {
        var items = new List<BackofficeModuleItemDto>();
        var tournamentAcademies = await (from assignment in db.AcademyTournamentAssignments.AsNoTracking()
                                         join academy in db.Academies.AsNoTracking() on assignment.AcademyId equals academy.Id
                                         select new { assignment.TournamentId, assignment.AcademyId, academy.Name })
            .ToDictionaryAsync(item => item.TournamentId, ct);
        var tournamentCounts = await db.TournamentParticipants.AsNoTracking()
            .GroupBy(item => item.TournamentId)
            .Select(group => new { TournamentId = group.Key, Registered = group.Count(item => item.Status == PublicationStatus.Active) })
            .ToDictionaryAsync(item => item.TournamentId, item => item.Registered, ct);
        var tournamentGameCounts = await db.TournamentPairings.AsNoTracking()
            .Where(item => item.GameId != null)
            .GroupBy(item => item.TournamentId)
            .Select(group => new { TournamentId = group.Key, Games = group.Count() })
            .ToDictionaryAsync(item => item.TournamentId, item => item.Games, ct);
        var activeTournamentRounds = await db.TournamentRounds.AsNoTracking()
            .Where(item => item.Status == TournamentRoundStatus.Active)
            .GroupBy(item => item.TournamentId)
            .Select(group => new { TournamentId = group.Key, CurrentRound = group.Max(item => item.Number) })
            .ToDictionaryAsync(item => item.TournamentId, item => item.CurrentRound, ct);
        var tournamentProfiles = await db.TournamentConfigurationProfiles.AsNoTracking().ToDictionaryAsync(item => item.TournamentId, ct);
        var tournamentTrainerNames = await db.Users.AsNoTracking().ToDictionaryAsync(item => item.Id, item => item.DisplayName, ct);
        var tournamentPositionNames = await db.GamePositions.AsNoTracking().ToDictionaryAsync(item => item.Id, item => item.Name, ct);
        foreach (var x in await db.GamePositions.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "GamePosition", null, x.Code, x.Name, x.Description, x.Status.ToString(), 0, "Posición de torneo", Details(("Uso", "Catálogo Top/Bottom de legacy; no almacena FEN"))));
        foreach (var x in await db.GameModes.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "GameMode", null, x.Code, x.Name, x.Description, x.Status.ToString(), 0, "Modalidad de juego", null));
        foreach (var x in await db.GameTimeControls.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "GameTimeControl", x.ModeId, $"{x.InitialMinutes}+{x.IncrementSeconds}", $"{x.InitialMinutes} + {x.IncrementSeconds}", string.Empty, x.Status.ToString(), 0, "Ritmo", Details(("Tiempo (minutos)", x.InitialMinutes), ("Incremento (segundos)", x.IncrementSeconds), ("Modalidad", x.ModeId))));
        foreach (var x in await db.GameVariantCatalogs.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "GameVariant", null, x.Code, x.Name, x.Description, x.Status.ToString(), 0, "Variante de juego", null));
        foreach (var x in await db.BotCategories.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "BotCategory", null, x.Code, x.Name, x.Description, x.Status.ToString(), x.SortOrder, "Categoría de bots", Details(("Orden", x.SortOrder), ("Imagen", x.ImageUrl))));
        foreach (var x in await db.Bots.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "Bot", x.CategoryId, x.Code, x.Name, x.Description, x.Status.ToString(), 0, $"Elo {x.Rating} · dificultad {x.Difficulty}", Details(("Categoría", x.CategoryId), ("Dificultad", x.Difficulty), ("Elo", x.Rating), ("Motor", x.EngineConfiguration), ("Espera mínima", x.MinThinkTimeSeconds), ("Espera máxima", x.MaxThinkTimeSeconds), ("Imagen", x.ImageUrl))));
        foreach (var x in await db.PuzzleTopics.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "PuzzleTopic", null, x.Code, x.Name, x.Description, x.Status.ToString(), x.SortOrder, "Tema de ejercicios", Details(("Orden", x.SortOrder), ("Icono", x.IconUrl))));
        foreach (var x in await db.Puzzles.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "Puzzle", x.TopicId, x.Code, x.Name, x.Description, x.Status.ToString(), x.SortOrder, $"{x.Mode} · {x.Difficulty}", Details(("Tema", x.TopicId), ("Orden", x.SortOrder), ("FEN", x.Fen), ("PGN", x.Pgn), ("Movimiento inicial", x.InitialMove), ("Movimiento final", x.FinalMove), ("Secuencia de solución", x.SolutionMoves), ("Modo", x.Mode), ("Dificultad de Rush", x.Difficulty), ("Pista", x.Hint), ("Máximo de intentos", x.MaximumAttempts))));
        foreach (var x in await db.LessonCategories.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "LessonCategory", null, x.Code, x.Name, x.Description, x.Status.ToString(), x.SortOrder, "Categoría de lecciones", Details(("Orden", x.SortOrder), ("Icono", x.IconUrl), ("Audio", x.AudioUrl))));
        foreach (var x in await db.Lessons.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "Lesson", x.CategoryId, x.Code, x.Name, x.Description, x.Status.ToString(), 0, $"{x.MaximumMoves} movimientos", Details(("Categoría", x.CategoryId), ("FEN", x.Fen), ("Máximo de movimientos", x.MaximumMoves))));
        foreach (var x in await db.Studies.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "Study", null, string.Empty, x.Title, x.Description, x.Status.ToString(), 0, x.Visibility.ToString(), Details(("Propietario", x.OwnerUserId), ("Visibilidad", x.Visibility), ("Creado", x.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture)))));
        foreach (var x in await db.StudyChapters.AsNoTracking().ToListAsync(ct)) items.Add(new(x.Id, "StudyChapter", x.StudyId, string.Empty, x.Name, string.Empty, "Active", x.SortOrder, x.Orientation, Details(("Estudio", x.StudyId), ("Orden", x.SortOrder), ("FEN", x.Fen), ("PGN", x.Pgn), ("Orientación", x.Orientation))));
        foreach (var x in await db.Tournaments.AsNoTracking().ToListAsync(ct))
        {
            tournamentAcademies.TryGetValue(x.Id, out var academy);
            tournamentProfiles.TryGetValue(x.Id, out var profile);
            items.Add(new(x.Id, "Tournament", null, x.Code, x.Name, string.Empty, x.Status.ToString(), 0, $"{x.Type} · {x.GameMode} · {x.InitialSeconds / 60}+{x.IncrementSeconds}", Details(("Academia", academy?.Name ?? "Sin academia"), ("AcademiaId", academy?.AcademyId), ("Entrenador", profile?.TrainerUserId is Guid trainerId ? tournamentTrainerNames.GetValueOrDefault(trainerId, "No registrado") : "Sin entrenador"), ("EntrenadorId", profile?.TrainerUserId), ("Tipo de evaluación", profile?.EvaluationType ?? TournamentEvaluationTypes.Evaluated), ("Posición inicial", profile?.InitialPositionId is Guid positionId ? tournamentPositionNames.GetValueOrDefault(positionId, "No registrada") : "No registrada"), ("Posición inicial Id", profile?.InitialPositionId), ("Duración manual", profile?.ManualDurationMinutes ?? x.InitialSeconds / 60m), ("Incremento manual", profile?.ManualIncrement ?? x.IncrementSeconds), ("Estado legacy", TournamentLegacyStatuses.From(x.Status)), ("Inicio", x.StartsAtUtc.ToString("O", CultureInfo.InvariantCulture)), ("Fin", x.EndsAtUtc.ToString("O", CultureInfo.InvariantCulture)), ("Tipo", x.Type), ("Modalidad", x.GameMode), ("Variante", x.Variant), ("FEN inicial", x.InitialFen ?? "No registrado"), ("Ritmo inicial", x.InitialSeconds), ("Incremento", x.IncrementSeconds), ("Rondas", x.Rounds), ("Ronda actual", activeTournamentRounds.GetValueOrDefault(x.Id)), ("Elo mínimo", x.MinimumRating), ("Elo máximo", x.MaximumRating), ("Jugadores mínimos", x.MinimumPlayers), ("Jugadores máximos", x.MaximumPlayers), ("Mínimo de partidas", x.MinimumGames), ("Min racha", x.MinimumStreak), ("Incremento racha", x.StreakIncrement), ("Max racha", x.MaximumStreak), ("Jugadores inscritos", tournamentCounts.GetValueOrDefault(x.Id)), ("Partidas", tournamentGameCounts.GetValueOrDefault(x.Id)), ("Visibilidad", x.Visibility))));
        }
        return items.OrderBy(x => x.Module).ThenBy(x => x.SortOrder).ThenBy(x => x.Name).ToArray();
    }

    public async Task<BackofficeModuleItemDto> CreateAsync(CreateBackofficeModuleItemRequest request, Guid actor, CancellationToken ct)
    {
        if (request.Module == "Tournament")
            await EnsureActiveTournamentConfigurationAsync(request.GameMode, request.Variant, request.InitialSeconds, request.IncrementSeconds, request.InitialFen, ct);
        ValidatePuzzleConfiguration(request.Module, request.Fen, request.SolutionMoves);
        ValidateStudyChapterFen(request.Module, request.Fen ?? InitialFen);
        ValidateStudyChapterPgn(request.Module, request.Pgn ?? "*", request.Fen ?? InitialFen);
        await EnsureActiveParentAsync(request.Module, request.ParentId, ct);
        var now = clock.UtcNow;
        object entity = request.Module switch
        {
            "GamePosition" => GamePositionCatalog.Create(request.Code, request.Name, request.Description, PublicationStatus.Active, now),
            "GameMode" => GameModeCatalog.Create(request.Code, request.Name, request.Description, PublicationStatus.Active, now),
            "GameTimeControl" => GameTimeControlCatalog.Create(Parent(request), request.InitialMinutes ?? 10, request.IncrementSeconds ?? 0, PublicationStatus.Active, now),
            "GameVariant" => CreateGameVariant(request, now),
            "BotCategory" => BotCategory.Create(request.Code, request.Name, request.Description, null, request.SortOrder, PublicationStatus.Active, now),
            "Bot" => BotProfile.Create(Parent(request), request.Code, request.Name, request.Description, request.Difficulty ?? 1, request.Rating ?? 0, request.EngineConfiguration ?? "level: 1", request.MinThinkTimeSeconds ?? 0, request.MaxThinkTimeSeconds ?? 0, PublicationStatus.Active, now),
            "PuzzleTopic" => PuzzleTopic.Create(request.Code, request.Name, request.Description, request.SortOrder, PublicationStatus.Active, now),
            "Puzzle" => Puzzle.Create(Parent(request), request.Code, request.Name, request.Description, request.SortOrder, request.Fen, request.Pgn ?? "*", request.InitialMove ?? "start", request.FinalMove ?? "end", request.SolutionMoves, request.Mode ?? "Normal", request.Hint, PublicationStatus.Active, now, request.MaximumAttempts ?? 3, ParsePuzzleDifficulty(request.PuzzleDifficulty)),
            "LessonCategory" => LessonCategory.Create(request.Code, request.Name, request.Description, request.SortOrder, PublicationStatus.Active, now),
            "Lesson" => Lesson.Create(Parent(request), request.Code, request.Name, request.Description, request.MaximumMoves ?? 1, request.Fen ?? "startpos", PublicationStatus.Active, now),
            "Study" => Study.Create(actor, request.Name, request.Description, ParseStudyVisibility(request.Visibility), PublicationStatus.Active, now),
            "StudyChapter" => StudyChapter.Create(Parent(request), request.Name, request.Fen ?? InitialFen, request.Pgn ?? "*", request.Mode ?? "white", request.SortOrder),
            "Tournament" => Tournament.Create(request.Code, request.Name, request.StartsAtUtc ?? now, request.EndsAtUtc ?? now.AddDays(1), request.TournamentType ?? "Arena", request.GameMode ?? "Standard", request.Variant ?? "Standard", request.InitialSeconds ?? 600, request.IncrementSeconds ?? 0, request.Rounds ?? 5, request.MinimumRating ?? 0, request.MaximumRating ?? 3500, request.MinimumPlayers ?? 4, request.MaximumPlayers ?? 500, request.Visibility ?? "Public", request.InitialFen, request.MinimumGames ?? 3, request.MinimumStreak ?? 1, request.StreakIncrement ?? 0.5m, request.MaximumStreak ?? 5),
            _ => throw new DomainException("backoffice.invalid_module", "Module is invalid.")
        };
        switch (entity)
        {
            case BotCategory category when request.ImageUrl is not null: category.UpdateImage(request.ImageUrl); break;
            case BotProfile bot when request.ImageUrl is not null: bot.UpdateImage(request.ImageUrl); break;
            case PuzzleTopic topic when request.ImageUrl is not null: topic.UpdateIcon(request.ImageUrl); break;
            case LessonCategory lessonCategory when request.ImageUrl is not null || request.AudioUrl is not null: lessonCategory.UpdateMedia(request.ImageUrl, request.AudioUrl); break;
        }
        if (entity is Tournament tournament && request.AcademyId is { } academyId)
        {
            if (!await db.Academies.AsNoTracking().AnyAsync(item => item.Id == academyId && item.IsActive, ct))
                throw new DomainException("tournament.academy_not_found", "The selected academy is not active.");
            db.AcademyTournamentAssignments.Add(Chess.Domain.Academy.AcademyTournamentAssignment.Create(academyId, tournament.Id, now));
        }
        if (entity is Tournament configuredTournament)
        {
            await EnsureTournamentLegacyReferencesAsync(request.TrainerUserId, request.InitialPositionId, ct);
            db.TournamentConfigurationProfiles.Add(TournamentConfigurationProfile.Create(configuredTournament.Id, request.TrainerUserId, request.EvaluationType, request.InitialPositionId, request.ManualDurationMinutes ?? (request.InitialSeconds ?? 600) / 60m, request.ManualIncrement ?? request.IncrementSeconds ?? 0));
        }
        db.Add(entity);
        await SaveChangesAsync(request.Module, ct);
        var id = (Guid)entity.GetType().GetProperty("Id")!.GetValue(entity)!;
        return (await ListAsync(ct)).Single(x => x.Id == id);
    }

    public async Task<BackofficeModuleItemDto> UpdateAsync(Guid id, UpdateBackofficeModuleItemRequest request, Guid actor, CancellationToken ct)
    {
        var status = Enum.TryParse<PublicationStatus>(request.Status, true, out var parsed) ? parsed : PublicationStatus.Active;
        switch (request.Module)
        {
            case "GamePosition":
            {
                var item = await RequiredAsync(db.GamePositions, id, ct);
                item.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                break;
            }
            case "GameMode":
            {
                var item = await RequiredAsync(db.GameModes, id, ct);
                item.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                break;
            }
            case "GameTimeControl":
            {
                var item = await RequiredAsync(db.GameTimeControls, id, ct);
                if (status != PublicationStatus.Archived) await EnsureActiveParentAsync("GameTimeControl", item.ModeId, ct);
                item.Update(request.InitialMinutes ?? item.InitialMinutes, request.IncrementSeconds ?? item.IncrementSeconds, status, clock.UtcNow);
                break;
            }
            case "GameVariant":
            {
                var item = await RequiredAsync(db.GameVariantCatalogs, id, ct);
                EnsureSupportedVariantCode(request.Code);
                item.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                break;
            }
            case "BotCategory":
            {
                var category = await RequiredAsync(db.BotCategories, id, ct);
                category.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                if (request.SortOrder is not null) category.UpdateSortOrder(request.SortOrder.Value);
                if (request.ImageUrl is not null) category.UpdateImage(request.ImageUrl);
                break;
            }
            case "Bot":
            {
                var bot = await RequiredAsync(db.Bots, id, ct);
                if (status != PublicationStatus.Archived) await EnsureActiveParentAsync("Bot", bot.CategoryId, ct);
                bot.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                if (request.Difficulty is not null || request.Rating is not null || request.EngineConfiguration is not null || request.MinThinkTimeSeconds is not null || request.MaxThinkTimeSeconds is not null)
                    bot.UpdateConfiguration(request.Difficulty ?? bot.Difficulty, request.Rating ?? bot.Rating, request.EngineConfiguration ?? bot.EngineConfiguration, request.MinThinkTimeSeconds ?? bot.MinThinkTimeSeconds, request.MaxThinkTimeSeconds ?? bot.MaxThinkTimeSeconds);
                if (request.ImageUrl is not null) bot.UpdateImage(request.ImageUrl);
                break;
            }
            case "PuzzleTopic":
            {
                var topic = await RequiredAsync(db.PuzzleTopics, id, ct);
                topic.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                if (request.SortOrder is not null) topic.UpdateSortOrder(request.SortOrder.Value);
                if (request.ImageUrl is not null) topic.UpdateIcon(request.ImageUrl);
                break;
            }
            case "Puzzle":
                var puzzle = await RequiredAsync(db.Puzzles, id, ct);
                if (status != PublicationStatus.Archived) await EnsureActiveParentAsync("Puzzle", puzzle.TopicId, ct);
                puzzle.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                if (request.SortOrder is not null || request.Fen is not null || request.Pgn is not null || request.InitialMove is not null || request.FinalMove is not null || request.SolutionMoves is not null || request.Mode is not null || request.Hint is not null || request.MaximumAttempts is not null || request.PuzzleDifficulty is not null)
                {
                    ValidatePuzzleConfiguration(request.Module, request.Fen ?? puzzle.Fen, request.SolutionMoves ?? puzzle.SolutionMoves);
                    puzzle.UpdateConfiguration(request.SortOrder ?? puzzle.SortOrder, request.Fen ?? puzzle.Fen, request.Pgn ?? puzzle.Pgn, request.InitialMove ?? puzzle.InitialMove, request.FinalMove ?? puzzle.FinalMove, request.SolutionMoves ?? puzzle.SolutionMoves, request.Mode ?? puzzle.Mode, request.Hint ?? puzzle.Hint, request.MaximumAttempts ?? puzzle.MaximumAttempts, request.PuzzleDifficulty is null ? puzzle.Difficulty : ParsePuzzleDifficulty(request.PuzzleDifficulty));
                }
                break;
            case "LessonCategory":
            {
                var category = await RequiredAsync(db.LessonCategories, id, ct);
                category.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                if (request.SortOrder is not null) category.UpdateSortOrder(request.SortOrder.Value);
                if (request.ImageUrl is not null || request.AudioUrl is not null) category.UpdateMedia(request.ImageUrl ?? category.IconUrl, request.AudioUrl ?? category.AudioUrl);
                break;
            }
            case "Lesson":
            {
                var lesson = await RequiredAsync(db.Lessons, id, ct);
                if (status != PublicationStatus.Archived) await EnsureActiveParentAsync("Lesson", lesson.CategoryId, ct);
                lesson.UpdateGeneral(request.Code, request.Name, request.Description, status, clock.UtcNow);
                if (request.MaximumMoves is not null || request.Fen is not null)
                    lesson.UpdateConfiguration(request.MaximumMoves ?? lesson.MaximumMoves, request.Fen ?? lesson.Fen);
                break;
            }
            case "Study":
                var study = await RequiredAsync(db.Studies, id, ct);
                study.Update(request.Name, request.Description, request.Visibility is null ? study.Visibility : ParseStudyVisibility(request.Visibility), status);
                break;
            case "StudyChapter":
            {
                var chapter = await RequiredAsync(db.StudyChapters, id, ct);
                var fen = request.Fen ?? chapter.Fen;
                ValidateStudyChapterFen(request.Module, fen);
                var pgn = request.Pgn ?? chapter.Pgn;
                ValidateStudyChapterPgn(request.Module, pgn, fen);
                chapter.Update(request.Name, fen, pgn, request.Mode ?? chapter.Orientation, request.SortOrder ?? chapter.SortOrder);
                break;
            }
            case "Tournament":
            {
                var tournament = await RequiredAsync(db.Tournaments, id, ct);
                tournament.UpdateGeneral(request.Code, request.Name);
                if (request.StartsAtUtc is not null || request.EndsAtUtc is not null || request.TournamentType is not null || request.GameMode is not null || request.Variant is not null || request.InitialSeconds is not null || request.IncrementSeconds is not null || request.Rounds is not null || request.MinimumRating is not null || request.MaximumRating is not null || request.MinimumPlayers is not null || request.MaximumPlayers is not null || request.Visibility is not null || request.MinimumGames is not null || request.MinimumStreak is not null || request.StreakIncrement is not null || request.MaximumStreak is not null)
                {
                    var variant = request.Variant ?? tournament.Variant;
                    var gameMode = request.GameMode ?? tournament.GameMode;
                    var initialSeconds = request.InitialSeconds ?? tournament.InitialSeconds;
                    var incrementSeconds = request.IncrementSeconds ?? tournament.IncrementSeconds;
                    var initialFen = request.InitialFen ?? tournament.InitialFen;
                    await EnsureActiveTournamentConfigurationAsync(gameMode, variant, initialSeconds, incrementSeconds, initialFen, ct);
                    tournament.UpdateConfiguration(
                        request.StartsAtUtc ?? tournament.StartsAtUtc,
                        request.EndsAtUtc ?? tournament.EndsAtUtc,
                        request.TournamentType ?? tournament.Type,
                        gameMode,
                        variant,
                        initialSeconds,
                        incrementSeconds,
                        request.Rounds ?? tournament.Rounds,
                        request.MinimumRating ?? tournament.MinimumRating,
                        request.MaximumRating ?? tournament.MaximumRating,
                        request.MinimumPlayers ?? tournament.MinimumPlayers,
                        request.MaximumPlayers ?? tournament.MaximumPlayers,
                        request.Visibility ?? tournament.Visibility,
                        initialFen,
                        request.MinimumGames ?? tournament.MinimumGames,
                        request.MinimumStreak ?? tournament.MinimumStreak,
                        request.StreakIncrement ?? tournament.StreakIncrement,
                        request.MaximumStreak ?? tournament.MaximumStreak);
                }
                if (request.ReplaceAcademyAssignment)
                {
                    var previousAssignment = await db.AcademyTournamentAssignments.SingleOrDefaultAsync(item => item.TournamentId == tournament.Id, ct);
                    if (request.AcademyId is not { } academyId)
                    {
                        if (tournament.Status is not (TournamentStatus.Draft or TournamentStatus.Scheduled))
                            throw new DomainException("tournament.cannot_reassign_academy", "Only draft or scheduled tournaments can be reassigned.");
                        if (previousAssignment is not null) db.AcademyTournamentAssignments.Remove(previousAssignment);
                    }
                    else
                    {
                        if (!await db.Academies.AsNoTracking().AnyAsync(item => item.Id == academyId && item.IsActive, ct))
                            throw new DomainException("tournament.academy_not_found", "The selected academy is not active.");
                        if (previousAssignment is null)
                            db.AcademyTournamentAssignments.Add(Chess.Domain.Academy.AcademyTournamentAssignment.Create(academyId, tournament.Id, clock.UtcNow));
                        else if (previousAssignment.AcademyId != academyId)
                        {
                            if (tournament.Status is not (TournamentStatus.Draft or TournamentStatus.Scheduled))
                                throw new DomainException("tournament.cannot_reassign_academy", "Only draft or scheduled tournaments can be reassigned.");
                            db.AcademyTournamentAssignments.Remove(previousAssignment);
                            db.AcademyTournamentAssignments.Add(Chess.Domain.Academy.AcademyTournamentAssignment.Create(academyId, tournament.Id, clock.UtcNow));
                        }
                    }
                }
                if (request.ReplaceLegacyConfiguration)
                {
                    if (tournament.Status is not (TournamentStatus.Draft or TournamentStatus.Scheduled))
                        throw new DomainException("tournament.cannot_reconfigure", "Only draft or scheduled tournaments can be reconfigured.");
                    await EnsureTournamentLegacyReferencesAsync(request.TrainerUserId, request.InitialPositionId, ct);
                    var profile = await db.TournamentConfigurationProfiles.SingleOrDefaultAsync(item => item.TournamentId == tournament.Id, ct);
                    if (profile is null)
                        db.TournamentConfigurationProfiles.Add(TournamentConfigurationProfile.Create(tournament.Id, request.TrainerUserId, request.EvaluationType, request.InitialPositionId, request.ManualDurationMinutes ?? tournament.InitialSeconds / 60m, request.ManualIncrement ?? tournament.IncrementSeconds));
                    else
                        profile.Update(request.TrainerUserId, request.EvaluationType ?? profile.EvaluationType, request.InitialPositionId, request.ManualDurationMinutes ?? profile.ManualDurationMinutes, request.ManualIncrement ?? profile.ManualIncrement);
                }
                break;
            }
            default: throw new DomainException("backoffice.invalid_module", "Module is invalid.");
        }
        await SaveChangesAsync(request.Module, ct);
        return (await ListAsync(ct)).Single(x => x.Id == id && x.Module == request.Module);
    }

    private static Chess.Domain.Training.BattleRushDifficulty ParsePuzzleDifficulty(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Chess.Domain.Training.BattleRushDifficulty.Normal;
        return Enum.TryParse<Chess.Domain.Training.BattleRushDifficulty>(value, true, out var difficulty)
            ? difficulty
            : throw new DomainException("puzzle.invalid_difficulty", "Puzzle difficulty is invalid.");
    }
    private async Task EnsureTournamentLegacyReferencesAsync(Guid? trainerUserId, Guid? initialPositionId, CancellationToken ct)
    {
        if (trainerUserId is Guid trainer && !await db.Users.AsNoTracking().AnyAsync(item => item.Id == trainer && item.IsActive, ct))
            throw new DomainException("tournament.trainer_not_found", "The selected trainer is not active.");
        if (initialPositionId is Guid position && !await db.GamePositions.AsNoTracking().AnyAsync(item => item.Id == position && item.Status == PublicationStatus.Active, ct))
            throw new DomainException("tournament.position_not_found", "The selected initial position is not active.");
    }

    private async Task EnsureActiveTournamentConfigurationAsync(string? gameMode, string? variant, int? initialSeconds, int? incrementSeconds, string? initialFen, CancellationToken ct)
    {
        var normalizedVariant = Chess.Domain.Games.GameVariants.NormalizeSupported(variant);
        if (!await db.GameVariantCatalogs.AsNoTracking().AnyAsync(item => item.Code == normalizedVariant && item.Status == PublicationStatus.Active, ct))
            throw new DomainException("tournament.variant_inactive", "The selected tournament variant is not active.");

        var modeCode = ManagedEntity.Required(gameMode, 40).ToLowerInvariant();
        var mode = await db.GameModes.AsNoTracking().SingleOrDefaultAsync(item => item.Code == modeCode && item.Status == PublicationStatus.Active, ct);
        if (mode is null)
            throw new DomainException("tournament.game_mode_inactive", "The selected tournament game mode is not active.");

        var seconds = initialSeconds ?? 0;
        var increment = incrementSeconds ?? 0;
        if (seconds < 60 || seconds % 60 != 0 || increment < 0)
            throw new DomainException("tournament.time_control_inactive", "The selected tournament time control is not active.");

        var minutes = seconds / 60;
        if (!await db.GameTimeControls.AsNoTracking().AnyAsync(item => item.ModeId == mode.Id && item.InitialMinutes == minutes && item.IncrementSeconds == increment && item.Status == PublicationStatus.Active, ct))
            throw new DomainException("tournament.time_control_inactive", "The selected tournament time control is not active for its game mode.");

        if (!string.IsNullOrWhiteSpace(initialFen) && !rulesEngine.IsValidFen(initialFen.Trim()))
            throw new DomainException("tournament.initial_fen_invalid", "The configured initial FEN is invalid.");
    }
    private static StudyVisibility ParseStudyVisibility(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return StudyVisibility.Private;
        return Enum.TryParse<StudyVisibility>(value, true, out var visibility)
            ? visibility
            : throw new DomainException("study.invalid_visibility", "Study visibility is invalid.");
    }

    public async Task ArchiveAsync(Guid id, string moduleName, Guid actor, CancellationToken ct)
    {
        var now = clock.UtcNow;
        switch (moduleName)
        {
            case "GamePosition":
            {
                var item = await RequiredAsync(db.GamePositions, id, ct);
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "GameMode":
            {
                var item = await RequiredAsync(db.GameModes, id, ct);
                if (await db.GameTimeControls.AsNoTracking().AnyAsync(timeControl => timeControl.ModeId == id && timeControl.Status != PublicationStatus.Archived, ct))
                    throw new DomainException("backoffice.archive_has_children", "Archive the time controls in this mode before archiving the mode.");
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "GameTimeControl":
            {
                var item = await RequiredAsync(db.GameTimeControls, id, ct);
                item.Update(item.InitialMinutes, item.IncrementSeconds, PublicationStatus.Archived, now);
                break;
            }
            case "GameVariant":
            {
                var item = await RequiredAsync(db.GameVariantCatalogs, id, ct);
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "BotCategory":
            {
                var item = await RequiredAsync(db.BotCategories, id, ct);
                if (await db.Bots.AsNoTracking().AnyAsync(bot => bot.CategoryId == id && bot.Status != PublicationStatus.Archived, ct))
                    throw new DomainException("backoffice.archive_has_children", "Archive the bots in this category before archiving the category.");
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "Bot":
            {
                var item = await RequiredAsync(db.Bots, id, ct);
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "PuzzleTopic":
            {
                var item = await RequiredAsync(db.PuzzleTopics, id, ct);
                if (await db.Puzzles.AsNoTracking().AnyAsync(puzzle => puzzle.TopicId == id && puzzle.Status != PublicationStatus.Archived, ct))
                    throw new DomainException("backoffice.archive_has_children", "Archive the exercises in this topic before archiving the topic.");
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "Puzzle":
            {
                var item = await RequiredAsync(db.Puzzles, id, ct);
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "LessonCategory":
            {
                var item = await RequiredAsync(db.LessonCategories, id, ct);
                if (await db.Lessons.AsNoTracking().AnyAsync(lesson => lesson.CategoryId == id && lesson.Status != PublicationStatus.Archived, ct))
                    throw new DomainException("backoffice.archive_has_children", "Archive the lessons in this category before archiving the category.");
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "Lesson":
            {
                var item = await RequiredAsync(db.Lessons, id, ct);
                item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Archived, now);
                break;
            }
            case "Study":
            {
                var item = await RequiredAsync(db.Studies, id, ct);
                item.UpdateGeneral(item.Title, item.Description, PublicationStatus.Archived);
                break;
            }
            case "Tournament":
            {
                var item = await RequiredAsync(db.Tournaments, id, ct);
                // A tournament is historical competition data, not a generic
                // publication row. Its safe logical archive is cancellation,
                // which is intentionally allowed only before play starts.
                item.Cancel();
                break;
            }
            default:
                throw new DomainException("backoffice.archive_unsupported", "This module cannot be archived from the catalog yet.");
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Restores an archived catalog row without changing its identity or parent.
    /// A child can only become active again when its own parent is active.
    /// </summary>
    public async Task RestoreAsync(Guid id, string moduleName, Guid actor, CancellationToken ct)
    {
        var now = clock.UtcNow;
        switch (moduleName)
        {
            case "GamePosition": { var item = await RequiredAsync(db.GamePositions, id, ct); EnsureArchived(item.Status); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "GameMode": { var item = await RequiredAsync(db.GameModes, id, ct); EnsureArchived(item.Status); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "GameTimeControl": { var item = await RequiredAsync(db.GameTimeControls, id, ct); EnsureArchived(item.Status); await EnsureActiveParentAsync("GameTimeControl", item.ModeId, ct); item.Update(item.InitialMinutes, item.IncrementSeconds, PublicationStatus.Active, now); break; }
            case "GameVariant": { var item = await RequiredAsync(db.GameVariantCatalogs, id, ct); EnsureArchived(item.Status); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "BotCategory": { var item = await RequiredAsync(db.BotCategories, id, ct); EnsureArchived(item.Status); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "Bot": { var item = await RequiredAsync(db.Bots, id, ct); EnsureArchived(item.Status); await EnsureActiveParentAsync("Bot", item.CategoryId, ct); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "PuzzleTopic": { var item = await RequiredAsync(db.PuzzleTopics, id, ct); EnsureArchived(item.Status); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "Puzzle": { var item = await RequiredAsync(db.Puzzles, id, ct); EnsureArchived(item.Status); await EnsureActiveParentAsync("Puzzle", item.TopicId, ct); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "LessonCategory": { var item = await RequiredAsync(db.LessonCategories, id, ct); EnsureArchived(item.Status); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "Lesson": { var item = await RequiredAsync(db.Lessons, id, ct); EnsureArchived(item.Status); await EnsureActiveParentAsync("Lesson", item.CategoryId, ct); item.UpdateGeneral(item.Code, item.Name, item.Description, PublicationStatus.Active, now); break; }
            case "Study": { var item = await RequiredAsync(db.Studies, id, ct); EnsureArchived(item.Status); item.Update(item.Title, item.Description, item.Visibility, PublicationStatus.Active); break; }
            default: throw new DomainException("backoffice.restore_unsupported", "This record type cannot be restored from the catalog.");
        }
        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Removes an archived catalog record only after proving that no durable
    /// business or history row still depends on it. It deliberately never
    /// cascades a delete to player history, payments, games or classroom work.
    /// </summary>
    public async Task PermanentlyDeleteAsync(Guid id, string moduleName, Guid actor, CancellationToken ct)
    {
        switch (moduleName)
        {
            case "GamePosition":
            {
                var item = await RequiredAsync(db.GamePositions, id, ct);
                EnsureArchived(item.Status);
                db.GamePositions.Remove(item);
                break;
            }
            case "GameMode":
            {
                var item = await RequiredAsync(db.GameModes, id, ct);
                EnsureArchived(item.Status);
                await EnsureNoDependenciesAsync(db.GameTimeControls.AsNoTracking().AnyAsync(x => x.ModeId == id, ct));
                await EnsureNoDependenciesAsync(db.Tournaments.AsNoTracking().AnyAsync(x => x.GameMode == item.Code, ct));
                db.GameModes.Remove(item);
                break;
            }
            case "GameTimeControl":
            {
                var item = await RequiredAsync(db.GameTimeControls, id, ct);
                EnsureArchived(item.Status);
                var mode = await RequiredAsync(db.GameModes, item.ModeId, ct);
                await EnsureNoDependenciesAsync(db.Tournaments.AsNoTracking().AnyAsync(x => x.GameMode == mode.Code && x.InitialSeconds == item.InitialMinutes * 60 && x.IncrementSeconds == item.IncrementSeconds, ct));
                db.GameTimeControls.Remove(item);
                break;
            }
            case "GameVariant":
            {
                var item = await RequiredAsync(db.GameVariantCatalogs, id, ct);
                EnsureArchived(item.Status);
                await EnsureNoDependenciesAsync(db.Games.AsNoTracking().AnyAsync(x => x.Variant == item.Code, ct));
                await EnsureNoDependenciesAsync(db.GameChallenges.AsNoTracking().AnyAsync(x => x.Variant == item.Code, ct));
                await EnsureNoDependenciesAsync(db.GameMatchmakingTickets.AsNoTracking().AnyAsync(x => x.Variant == item.Code, ct));
                await EnsureNoDependenciesAsync(db.Tournaments.AsNoTracking().AnyAsync(x => x.Variant == item.Code, ct));
                db.GameVariantCatalogs.Remove(item);
                break;
            }
            case "BotCategory":
            {
                var item = await RequiredAsync(db.BotCategories, id, ct);
                EnsureArchived(item.Status);
                await EnsureNoDependenciesAsync(db.Bots.AsNoTracking().AnyAsync(x => x.CategoryId == id, ct));
                db.BotCategories.Remove(item);
                break;
            }
            case "Bot":
            {
                var item = await RequiredAsync(db.Bots, id, ct);
                EnsureArchived(item.Status);
                db.Bots.Remove(item);
                break;
            }
            case "PuzzleTopic":
            {
                var item = await RequiredAsync(db.PuzzleTopics, id, ct);
                EnsureArchived(item.Status);
                await EnsureNoDependenciesAsync(db.Puzzles.AsNoTracking().AnyAsync(x => x.TopicId == id, ct));
                db.PuzzleTopics.Remove(item);
                break;
            }
            case "Puzzle":
            {
                var item = await RequiredAsync(db.Puzzles, id, ct);
                EnsureArchived(item.Status);
                await EnsureNoDependenciesAsync(db.TrainingPuzzleAttempts.AsNoTracking().AnyAsync(x => x.PuzzleId == id, ct));
                await EnsureNoDependenciesAsync(db.BattleRushPuzzles.AsNoTracking().AnyAsync(x => x.PuzzleId == id, ct));
                await EnsureNoDependenciesAsync(db.BattleRushAttempts.AsNoTracking().AnyAsync(x => x.PuzzleId == id, ct));
                await EnsureNoDependenciesAsync(db.RushPuzzles.AsNoTracking().AnyAsync(x => x.PuzzleId == id, ct));
                await EnsureNoDependenciesAsync(db.RushAttempts.AsNoTracking().AnyAsync(x => x.PuzzleId == id, ct));
                await EnsureNoDependenciesAsync(db.ClassroomAssignments.AsNoTracking().AnyAsync(x => x.PuzzleId == id, ct));
                db.Puzzles.Remove(item);
                break;
            }
            case "LessonCategory":
            {
                var item = await RequiredAsync(db.LessonCategories, id, ct);
                EnsureArchived(item.Status);
                await EnsureNoDependenciesAsync(db.Lessons.AsNoTracking().AnyAsync(x => x.CategoryId == id, ct));
                db.LessonCategories.Remove(item);
                break;
            }
            case "Lesson":
            {
                var item = await RequiredAsync(db.Lessons, id, ct);
                EnsureArchived(item.Status);
                db.Lessons.Remove(item);
                break;
            }
            case "Study":
            {
                var item = await RequiredAsync(db.Studies, id, ct);
                EnsureArchived(item.Status);
                await EnsureNoDependenciesAsync(db.StudyChapters.AsNoTracking().AnyAsync(x => x.StudyId == id, ct));
                await EnsureNoDependenciesAsync(db.StudyGuests.AsNoTracking().AnyAsync(x => x.StudyId == id, ct));
                await EnsureNoDependenciesAsync(db.StudyShareLinks.AsNoTracking().AnyAsync(x => x.StudyId == id, ct));
                db.Studies.Remove(item);
                break;
            }
            case "Tournament":
            {
                var item = await RequiredAsync(db.Tournaments, id, ct);
                if (item.Status != TournamentStatus.Cancelled)
                    throw new DomainException("backoffice.delete_requires_archive", "Cancel the tournament before permanently deleting it.");
                await EnsureNoDependenciesAsync(db.AcademyTournamentAssignments.AsNoTracking().AnyAsync(x => x.TournamentId == id, ct));
                await EnsureNoDependenciesAsync(db.TournamentParticipants.AsNoTracking().AnyAsync(x => x.TournamentId == id, ct));
                await EnsureNoDependenciesAsync(db.TournamentRounds.AsNoTracking().AnyAsync(x => x.TournamentId == id, ct));
                await EnsureNoDependenciesAsync(db.TournamentPairings.AsNoTracking().AnyAsync(x => x.TournamentId == id, ct));
                db.Tournaments.Remove(item);
                break;
            }
            default:
                throw new DomainException("backoffice.permanent_delete_unsupported", "This record type cannot be permanently deleted until it has a logical archival lifecycle.");
        }

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new DomainException("backoffice.delete_has_dependencies", "The record still has related information and cannot be permanently deleted.");
        }
    }

    private static void EnsureArchived(PublicationStatus status)
    {
        if (status != PublicationStatus.Archived)
            throw new DomainException("backoffice.delete_requires_archive", "Archive the record before permanently deleting it.");
    }

    private static async Task EnsureNoDependenciesAsync(Task<bool> hasDependencies)
    {
        if (await hasDependencies)
            throw new DomainException("backoffice.delete_has_dependencies", "The record still has related information and cannot be permanently deleted.");
    }

    private static Guid Parent(CreateBackofficeModuleItemRequest request) => request.ParentId is { } id && id != Guid.Empty ? id : throw new DomainException("backoffice.parent_required", "Parent is required.");
    private async Task EnsureActiveParentAsync(string module, Guid? parentId, CancellationToken ct)
    {
        if (module == "GameTimeControl" && (!parentId.HasValue || !await db.GameModes.AsNoTracking().AnyAsync(item => item.Id == parentId && item.Status == PublicationStatus.Active, ct)))
            throw new DomainException("backoffice.parent_archived", "An active time control requires an active game mode.");
        if (module == "Bot" && (!parentId.HasValue || !await db.BotCategories.AsNoTracking().AnyAsync(item => item.Id == parentId && item.Status == PublicationStatus.Active, ct)))
            throw new DomainException("backoffice.parent_archived", "An active bot requires an active category.");
        if (module == "Puzzle" && (!parentId.HasValue || !await db.PuzzleTopics.AsNoTracking().AnyAsync(item => item.Id == parentId && item.Status == PublicationStatus.Active, ct)))
            throw new DomainException("backoffice.parent_archived", "An active exercise requires an active topic.");
        if (module == "Lesson" && (!parentId.HasValue || !await db.LessonCategories.AsNoTracking().AnyAsync(item => item.Id == parentId && item.Status == PublicationStatus.Active, ct)))
            throw new DomainException("backoffice.parent_archived", "An active lesson requires an active category.");
    }
    private static GameVariantCatalog CreateGameVariant(CreateBackofficeModuleItemRequest request, DateTimeOffset now)
    {
        EnsureSupportedVariantCode(request.Code);
        return GameVariantCatalog.Create(request.Code.Trim().ToLowerInvariant(), request.Name, request.Description, PublicationStatus.Active, now);
    }
    private static void EnsureSupportedVariantCode(string? code)
    {
        var normalized = (code ?? string.Empty).Trim().ToLowerInvariant();
        if (!Chess.Domain.Games.GameVariants.Catalog.Any(item => item.Code == normalized && item.IsRulesComplete))
            throw new DomainException("game_configuration.variant_unsupported", "Only variants with a server rules implementation can be configured.");
    }
    private void ValidatePuzzleConfiguration(string module, string? fen, string? solutionMoves)
    {
        if (module != "Puzzle") return;
        if (string.IsNullOrWhiteSpace(fen))
            throw new DomainException("puzzle.fen_required", "An exercise requires an initial FEN so it can be solved on the board.");
        if (!string.IsNullOrWhiteSpace(fen) && !rulesEngine.IsValidFen(fen.Trim()))
            throw new DomainException("puzzle.invalid_fen", "Puzzle FEN is invalid.");
        if (string.IsNullOrWhiteSpace(solutionMoves)) return;
        if (string.IsNullOrWhiteSpace(fen)) throw new DomainException("puzzle.solution_requires_fen", "A puzzle solution sequence requires an initial FEN.");
        var currentFen = fen.Trim();
        foreach (var token in solutionMoves.Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (token.Length is < 4 or > 5 || !IsSquare(token[..2]) || !IsSquare(token[2..4]) || (token.Length == 5 && token[4] is not ('q' or 'r' or 'b' or 'n' or 'Q' or 'R' or 'B' or 'N')))
                throw new DomainException("puzzle.invalid_solution", "Solution moves must use coordinate notation, for example e2e4.");
            currentFen = rulesEngine.ApplyMove(currentFen, token[..2], token[2..4], token.Length == 5 ? token[4].ToString() : null).FenAfter;
        }
    }
    private void ValidateStudyChapterFen(string module, string fen)
    {
        if (module == "StudyChapter" && !rulesEngine.IsValidFen(fen.Trim()))
            throw new DomainException("study.invalid_fen", "Study chapter FEN is invalid.");
    }
    private void ValidateStudyChapterPgn(string module, string pgn, string fen)
    {
        if (module == "StudyChapter" && !rulesEngine.IsValidPgn(pgn, fen))
            throw new DomainException("study.invalid_pgn", "Study chapter PGN is invalid.");
    }
    private async Task SaveChangesAsync(string module, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException exception) when (module == "StudyChapter" && FindSqlException(exception)?.Number is 2601 or 2627)
        {
            db.ChangeTracker.Clear();
            throw new DomainException("study.chapter_order_conflict", "Another chapter already uses that order in this study.");
        }
    }
    private static SqlException? FindSqlException(Exception exception) => exception switch
    {
        SqlException sqlException => sqlException,
        _ when exception.InnerException is not null => FindSqlException(exception.InnerException),
        _ => null
    };
    private static bool IsSquare(string value) => value.Length == 2 && value[0] is >= 'a' and <= 'h' && value[1] is >= '1' and <= '8';
    private static Dictionary<string, string> Details(params (string Key, object? Value)[] values) => values.ToDictionary(x => x.Key, x => x.Value switch { null => "No registrado", IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture), _ => x.Value!.ToString()! });
    private static async Task<T> RequiredAsync<T>(DbSet<T> set, Guid id, CancellationToken ct) where T : class => await set.FindAsync([id], ct) ?? throw new DomainException("backoffice.not_found", "The record was not found.");
}
