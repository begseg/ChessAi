using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Chess.Domain.Training;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace Chess.Infrastructure.Persistence;

internal sealed class TrainingService(ChessDbContext db, IClock clock, ITrainingRealtimePublisher? realtime = null) : ITrainingService
{
    // The legacy session chooses a bounded set of candidates and opens one
    // puzzle at a time. A catalogue response must never create thousands of
    // simultaneous board workspaces in the browser.
    private const int TrainingCatalogueLimit = 120;

    private async Task EnsureActiveUserAsync(Guid userId, CancellationToken ct)
    {
        if (!await db.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsActive, ct))
            throw new DomainException("identity.invalid_session", "The authenticated user is no longer active.");
    }

    public async Task<IReadOnlyCollection<TrainingPuzzleDto>> ListPuzzlesAsync(Guid userId, Guid? topicId, string? mode, string? difficulty, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        var normalizedMode = (mode ?? string.Empty).Trim();
        if (normalizedMode.Length > 40) throw new DomainException("training.invalid_mode_filter", "The training mode filter is invalid.");
        var normalizedDifficulty = (difficulty ?? string.Empty).Trim();
        BattleRushDifficulty? selectedDifficulty = null;
        if (normalizedDifficulty.Length != 0 && Enum.TryParse<BattleRushDifficulty>(normalizedDifficulty, true, out var parsedDifficulty)) selectedDifficulty = parsedDifficulty;
        if (normalizedDifficulty.Length > 20 || (normalizedDifficulty.Length != 0 && selectedDifficulty is null))
            throw new DomainException("training.invalid_difficulty_filter", "The training difficulty filter is invalid.");
        var query = from puzzle in db.Puzzles.AsNoTracking()
                    join topic in db.PuzzleTopics.AsNoTracking() on puzzle.TopicId equals topic.Id
                    where puzzle.Status == PublicationStatus.Active && topic.Status == PublicationStatus.Active
                    select new { Puzzle = puzzle, TopicName = topic.Name, TopicOrder = topic.SortOrder };
        if (topicId is Guid selectedTopicId) query = query.Where(row => row.Puzzle.TopicId == selectedTopicId);
        if (normalizedMode.Length != 0) query = query.Where(row => row.Puzzle.Mode == normalizedMode);
        if (selectedDifficulty is BattleRushDifficulty requestedDifficulty) query = query.Where(row => row.Puzzle.Difficulty == requestedDifficulty);
        var puzzles = await query.OrderBy(row => row.TopicOrder).ThenBy(row => row.Puzzle.SortOrder).ThenBy(row => row.Puzzle.Name).Take(TrainingCatalogueLimit).ToListAsync(ct);
        var puzzleIds = puzzles.Select(row => row.Puzzle.Id).ToArray();
        var attempts = puzzleIds.Length == 0 ? [] : await db.TrainingPuzzleAttempts.AsNoTracking().Where(attempt => attempt.UserId == userId && puzzleIds.Contains(attempt.PuzzleId)).ToListAsync(ct);
        return puzzles.Select(row =>
        {
            var puzzleAttempts = attempts.Where(attempt => attempt.PuzzleId == row.Puzzle.Id).ToArray();
            var isSolved = puzzleAttempts.Any(attempt => attempt.IsCorrect);
            var reviewAvailable = isSolved || puzzleAttempts.Length >= row.Puzzle.MaximumAttempts;
            var solution = string.IsNullOrWhiteSpace(row.Puzzle.SolutionMoves) ? row.Puzzle.FinalMove : row.Puzzle.SolutionMoves;
            return new TrainingPuzzleDto(row.Puzzle.Id, row.Puzzle.TopicId, row.TopicName, row.Puzzle.Code, row.Puzzle.Name, row.Puzzle.Description, row.Puzzle.Fen, row.Puzzle.InitialMove, row.Puzzle.Hint, row.Puzzle.SortOrder, row.Puzzle.Mode, row.Puzzle.Difficulty.ToString(), puzzleAttempts.Length, row.Puzzle.MaximumAttempts, isSolved, reviewAvailable ? solution : null);
        }).ToArray();
    }

    public async Task<IReadOnlyCollection<TrainingTopicDto>> ListTopicsAsync(Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        return await (from topic in db.PuzzleTopics.AsNoTracking()
                      where topic.Status == PublicationStatus.Active
                      join puzzle in db.Puzzles.AsNoTracking().Where(item => item.Status == PublicationStatus.Active)
                          on topic.Id equals puzzle.TopicId into puzzles
                      orderby topic.SortOrder, topic.Name
                      select new TrainingTopicDto(
                          topic.Id,
                          topic.Code,
                          topic.Name,
                          topic.Description,
                          topic.IconUrl,
                          topic.SortOrder,
                          puzzles.Count()))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyCollection<TrainingDifficultyCountDto>> GetPuzzleDifficultyCountsAsync(Guid userId, Guid? topicId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        var query = db.Puzzles.AsNoTracking().Where(puzzle => puzzle.Status == PublicationStatus.Active && puzzle.Mode == "Normal");
        if (topicId is Guid selectedTopicId) query = query.Where(puzzle => puzzle.TopicId == selectedTopicId);
        var counts = await query.GroupBy(puzzle => puzzle.Difficulty).Select(group => new { Difficulty = group.Key, Count = group.Count() }).ToArrayAsync(ct);
        return Enum.GetValues<BattleRushDifficulty>().Select(difficulty => new TrainingDifficultyCountDto(difficulty.ToString(), counts.SingleOrDefault(count => count.Difficulty == difficulty)?.Count ?? 0)).ToArray();
    }

    public async Task<TrainingProgressDto> GetProgressAsync(Guid userId, CancellationToken ct)
    {
        var puzzles = await (from puzzle in db.Puzzles.AsNoTracking()
                             join topic in db.PuzzleTopics.AsNoTracking() on puzzle.TopicId equals topic.Id
                             where puzzle.Status == PublicationStatus.Active && topic.Status == PublicationStatus.Active
                             select new { puzzle.Id, puzzle.TopicId, topic.Name }).ToArrayAsync(ct);
        var puzzleIds = puzzles.Select(item => item.Id).ToArray();
        var attempts = puzzleIds.Length == 0 ? [] : await db.TrainingPuzzleAttempts.AsNoTracking()
            .Where(item => item.UserId == userId && puzzleIds.Contains(item.PuzzleId)).ToArrayAsync(ct);
        var solved = attempts.Where(item => item.IsCorrect).Select(item => item.PuzzleId).Distinct().ToHashSet();
        var topics = puzzles.GroupBy(item => new { item.TopicId, item.Name }).OrderBy(item => item.Key.Name)
            .Select(group => new TrainingTopicProgressDto(group.Key.TopicId, group.Key.Name, group.Count(), group.Count(item => solved.Contains(item.Id)))).ToArray();
        // Local transparent rule: one point per solved exercise; it is deliberately not Elo.
        return new TrainingProgressDto(puzzles.Length, solved.Count, attempts.Length, solved.Count, topics);
    }

    public async Task<TrainingPuzzleAttemptDto> SubmitAttemptAsync(Guid puzzleId, SubmitTrainingPuzzleAttemptRequest request, Guid userId, CancellationToken ct)
    {
        try
        {
            return await RetrySqlDeadlockAsync(() => SubmitAttemptCoreAsync(puzzleId, request, userId, ct), ct);
        }
        catch (DbUpdateException exception) when (request.CommandId.HasValue && IsDuplicateTrainingAttemptCommand(exception))
        {
            db.ChangeTracker.Clear();
            var replay = await FindTrainingAttemptReplayAsync(puzzleId, userId, request.CommandId.Value, ct);
            if (replay is not null) return replay;
            throw;
        }
    }

    public async Task<TrainingPuzzleStepDto> ValidatePuzzleStepAsync(Guid puzzleId, ValidateTrainingPuzzleStepRequest request, Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        var puzzle = await db.Puzzles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == puzzleId && item.Status == PublicationStatus.Active, ct)
            ?? throw new DomainException("training.puzzle_not_found", "The puzzle was not found.");
        var priorAttempts = await db.TrainingPuzzleAttempts.AsNoTracking()
            .Where(attempt => attempt.PuzzleId == puzzleId && attempt.UserId == userId)
            .ToArrayAsync(ct);
        if (priorAttempts.Any(attempt => attempt.IsCorrect)) throw new DomainException("training.puzzle_already_solved", "This puzzle is already solved.");
        if (priorAttempts.Length >= puzzle.MaximumAttempts) throw new DomainException("training.attempt_limit_reached", "No attempts remain for this puzzle.");

        var expected = SplitPuzzleMoves(string.IsNullOrWhiteSpace(puzzle.SolutionMoves) ? puzzle.FinalMove : puzzle.SolutionMoves);
        var submitted = SplitPuzzleMoves(request.Answer);
        if (expected.Length == 0 || submitted.Length == 0 || submitted.Length > expected.Length || submitted.Length % 2 == 0)
            throw new DomainException("training.invalid_step", "The puzzle step is invalid.");

        var accepted = submitted.Select(NormalizePuzzleMove).SequenceEqual(expected.Take(submitted.Length).Select(NormalizePuzzleMove));
        if (!accepted) return new TrainingPuzzleStepDto(false, [], false);

        if (submitted.Length == expected.Length) return new TrainingPuzzleStepDto(true, [], true);
        var automaticMove = expected[submitted.Length];
        return new TrainingPuzzleStepDto(true, [automaticMove], submitted.Length + 1 == expected.Length);
    }

    private static string[] SplitPuzzleMoves(string? value) => (value ?? string.Empty)
        .Split([',', ';', ' ', '\r', '\n', '\t'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string NormalizePuzzleMove(string value) => string.Concat(value.Where(character => !char.IsWhiteSpace(character))).ToLowerInvariant();

    private async Task<TrainingPuzzleAttemptDto> SubmitAttemptCoreAsync(Guid puzzleId, SubmitTrainingPuzzleAttemptRequest request, Guid userId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var puzzle = await db.Puzzles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == puzzleId && item.Status == PublicationStatus.Active, ct)
            ?? throw new DomainException("training.puzzle_not_found", "The puzzle was not found.");
        await EnsureActiveUserAsync(userId, ct);
        var expected = string.IsNullOrWhiteSpace(puzzle.SolutionMoves) ? puzzle.FinalMove : puzzle.SolutionMoves;
        var isCorrect = TrainingPuzzleAttempt.Normalize(request.Answer) == TrainingPuzzleAttempt.Normalize(expected);
        var priorAttempts = await db.TrainingPuzzleAttempts.Where(attempt => attempt.PuzzleId == puzzleId && attempt.UserId == userId).OrderBy(attempt => attempt.SubmittedAtUtc).ThenBy(attempt => attempt.Id).ToListAsync(ct);
        if (request.CommandId is Guid commandId)
        {
            var existing = priorAttempts.SingleOrDefault(attempt => attempt.CommandId == commandId);
            if (existing is not null)
            {
                if (transaction is not null) await transaction.CommitAsync(ct);
                return ToTrainingAttemptDto(existing, priorAttempts);
            }
        }
        if (priorAttempts.Any(attempt => attempt.IsCorrect)) throw new DomainException("training.puzzle_already_solved", "This puzzle is already solved.");
        var attemptsUsed = priorAttempts.Count;
        if (attemptsUsed >= puzzle.MaximumAttempts) throw new DomainException("training.attempt_limit_reached", "No attempts remain for this puzzle.");
        var attemptNumber = attemptsUsed + 1;
        var attempt = TrainingPuzzleAttempt.Create(puzzleId, userId, request.Answer, isCorrect, clock.UtcNow, request.CommandId);
        db.TrainingPuzzleAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new TrainingPuzzleAttemptDto(puzzleId, attemptNumber, isCorrect, attempt.SubmittedAtUtc);
    }

    private async Task<TrainingPuzzleAttemptDto?> FindTrainingAttemptReplayAsync(Guid puzzleId, Guid userId, Guid commandId, CancellationToken ct)
    {
        var attempts = await db.TrainingPuzzleAttempts.AsNoTracking().Where(attempt => attempt.PuzzleId == puzzleId && attempt.UserId == userId).OrderBy(attempt => attempt.SubmittedAtUtc).ThenBy(attempt => attempt.Id).ToListAsync(ct);
        var existing = attempts.SingleOrDefault(attempt => attempt.CommandId == commandId);
        return existing is null ? null : ToTrainingAttemptDto(existing, attempts);
    }

    private static TrainingPuzzleAttemptDto ToTrainingAttemptDto(TrainingPuzzleAttempt attempt, IReadOnlyList<TrainingPuzzleAttempt> orderedAttempts) =>
        new(attempt.PuzzleId, orderedAttempts.TakeWhile(item => item.Id != attempt.Id).Count() + 1, attempt.IsCorrect, attempt.SubmittedAtUtc);

    private static bool IsDuplicateTrainingAttemptCommand(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_PuzzleAttempts_PuzzleId_UserId_CommandId", StringComparison.OrdinalIgnoreCase) == true;

    private async Task<T> RetrySqlDeadlockAsync<T>(Func<Task<T>> operation, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try { return await operation(); }
            catch (Exception exception) when (db.Database.IsSqlServer() && FindSqlException(exception)?.Number == 1205 && attempt < maximumAttempts)
            {
                db.ChangeTracker.Clear();
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }
    }

    private static SqlException? FindSqlException(Exception exception) => exception switch
    {
        SqlException sqlException => sqlException,
        _ when exception.InnerException is not null => FindSqlException(exception.InnerException),
        _ => null
    };

    public async Task<BattleRushConfigurationDto?> GetBattleRushConfigurationAsync(CancellationToken ct)
    {
        var configuration = await db.BattleRushConfigurations.AsNoTracking().SingleOrDefaultAsync(item => item.IsActive, ct);
        return configuration is null ? null : Map(configuration);
    }

    public async Task<BattleRushConfigurationDto> SaveBattleRushConfigurationAsync(SaveBattleRushConfigurationRequest request, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var configuration = await db.BattleRushConfigurations.SingleOrDefaultAsync(item => item.IsActive, ct);
        if (configuration is null)
        {
            if (request.ExpectedRevision.HasValue)
                throw new DomainException("battle_rush.configuration_conflict", "The Battle Rush configuration changed before it was created.");
            configuration = BattleRushConfiguration.Create(request.DurationMinutes, request.TargetExercises, request.MaximumErrors, now);
            db.BattleRushConfigurations.Add(configuration);
        }
        else
        {
            if (!request.ExpectedRevision.HasValue || request.ExpectedRevision.Value != configuration.Revision)
                throw new DomainException("battle_rush.configuration_conflict", "The Battle Rush configuration changed while it was being edited.");
            db.Entry(configuration).Property(item => item.Revision).OriginalValue = request.ExpectedRevision.Value;
            configuration.Update(request.DurationMinutes, request.TargetExercises, request.MaximumErrors, true, now);
        }
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException("battle_rush.configuration_conflict", "The Battle Rush configuration changed while it was being saved.");
        }
        catch (DbUpdateException exception) when (IsDuplicateActiveBattleRushConfiguration(exception))
        {
            throw new DomainException("battle_rush.configuration_conflict", "The Battle Rush configuration changed before it was created.");
        }
        return Map(configuration);
    }

    public async Task<IReadOnlyCollection<AdminBattleRushDto>> ListBattlesForAdministrationAsync(CancellationToken ct)
    {
        var rows = await (from battle in db.BattleRushes.AsNoTracking()
                          join challenger in db.Users.AsNoTracking() on battle.ChallengerUserId equals challenger.Id
                          join opponent in db.Users.AsNoTracking() on battle.OpponentUserId equals opponent.Id
                          orderby battle.CreatedAtUtc descending
                          select new { Battle = battle, ChallengerName = challenger.DisplayName, OpponentName = opponent.DisplayName }).Take(200).ToArrayAsync(ct);
        var ids = rows.Select(row => row.Battle.Id).ToArray();
        var attempts = ids.Length == 0 ? [] : await db.BattleRushAttempts.AsNoTracking()
            .Where(attempt => ids.Contains(attempt.BattleRushId)).ToArrayAsync(ct);
        var attemptCounts = attempts.GroupBy(attempt => attempt.BattleRushId).ToDictionary(group => group.Key, group => group.Count());
        return rows.Select(row => MapAdminBattle(row.Battle, row.ChallengerName, row.OpponentName, attemptCounts.GetValueOrDefault(row.Battle.Id))).ToArray();
    }

    public async Task<AdminBattleRushDto> CancelBattleForAdministrationAsync(Guid battleId, CancellationToken ct)
    {
        try
        {
            var battle = await db.BattleRushes.SingleOrDefaultAsync(item => item.Id == battleId, ct)
                ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
            battle.CancelAdministratively(clock.UtcNow);
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var persisted = await db.BattleRushes.AsNoTracking().SingleOrDefaultAsync(item => item.Id == battleId, ct)
                ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
            if (persisted.Status != BattleRushStatus.Cancelled)
                throw new DomainException("battle_rush.concurrent_update", "The battle changed while it was being cancelled.");
        }

        var result = await LoadBattleForAdministrationAsync(battleId, ct);
        var participant = await db.BattleRushes.AsNoTracking().Where(item => item.Id == battleId).Select(item => item.ChallengerUserId).SingleAsync(ct);
        await PublishBattleUpdatedAsync(await LoadBattleAsync(battleId, participant, ct), ct);
        return result;
    }

    public async Task<IReadOnlyCollection<BattleRushDto>> ListBattlesAsync(Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        await ExpireBattlesAsync(ct);
        var ids = await db.BattleRushes.AsNoTracking()
            .Where(item => item.ChallengerUserId == userId || item.OpponentUserId == userId)
            .OrderByDescending(item => item.CreatedAtUtc).Select(item => item.Id).ToArrayAsync(ct);
        var result = new List<BattleRushDto>(ids.Length);
        foreach (var id in ids) result.Add(await LoadBattleAsync(id, userId, ct));
        return result;
    }

    public async Task<BattleRushDto> CreateBattleAsync(CreateBattleRushRequest request, Guid userId, CancellationToken ct)
    {
        (BattleRushDto Battle, bool Created) outcome;
        try
        {
            outcome = await RetrySqlDeadlockAsync(() => CreateBattleCoreAsync(request, userId, ct), ct);
        }
        catch (DbUpdateException exception) when (request.CommandId.HasValue && IsDuplicateBattleCreationCommand(exception))
        {
            db.ChangeTracker.Clear();
            var existing = await db.BattleRushes.AsNoTracking().SingleOrDefaultAsync(item => item.ChallengerUserId == userId && item.CommandId == request.CommandId, ct);
            if (existing is null) throw;
            outcome = (await LoadBattleAsync(existing.Id, userId, ct), false);
        }
        if (outcome.Created) await PublishBattleUpdatedAsync(outcome.Battle, ct);
        return outcome.Battle;
    }

    private async Task<(BattleRushDto Battle, bool Created)> CreateBattleCoreAsync(CreateBattleRushRequest request, Guid userId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        await EnsureActiveUserAsync(userId, ct);
        if (request.CommandId is Guid commandId)
        {
            var existing = await db.BattleRushes.AsNoTracking().SingleOrDefaultAsync(item => item.ChallengerUserId == userId && item.CommandId == commandId, ct);
            if (existing is not null)
            {
                if (transaction is not null) await transaction.CommitAsync(ct);
                return (await LoadBattleAsync(existing.Id, userId, ct), false);
            }
        }
        if (!await db.Users.AsNoTracking().AnyAsync(item => item.Id == request.OpponentUserId && item.IsActive, ct))
            throw new DomainException("battle_rush.opponent_not_found", "The selected opponent is not available.");
        if (!Enum.TryParse<BattleRushDifficulty>(request.Difficulty, true, out var difficulty) || !Enum.TryParse<BattleRushOrigin>(request.Origin, true, out var origin))
            throw new DomainException("battle_rush.invalid_request", "Battle difficulty or origin is invalid.");
        // A friend challenge has the same trust boundary as legacy's "Buscar amigo":
        // it may only target a durable social relation, never the public player directory.
        if (origin == BattleRushOrigin.Friend && !await db.UserFriends.AsNoTracking()
                .AnyAsync(friend =>
                    (friend.UserId == userId && friend.FriendUserId == request.OpponentUserId)
                    || (friend.UserId == request.OpponentUserId && friend.FriendUserId == userId), ct))
            throw new DomainException("battle_rush.friend_required", "A friend challenge can only target one of your friends.");
        var activeConfiguration = await db.BattleRushConfigurations.AsNoTracking().SingleOrDefaultAsync(item => item.IsActive, ct);
        // Legacy treats the administrative row as optional defaults. When it is
        // absent or unavailable the game remains usable with 5 / 30 / 3, while a
        // friend challenge may override those values from its configuration modal.
        var durationMinutes = origin == BattleRushOrigin.Friend
            ? request.DurationMinutes ?? activeConfiguration?.DurationMinutes ?? 5
            : activeConfiguration?.DurationMinutes ?? 5;
        var requestedExercises = origin == BattleRushOrigin.Friend
            ? request.TargetExercises ?? activeConfiguration?.TargetExercises ?? 30
            : activeConfiguration?.TargetExercises ?? 30;
        var maximumErrors = origin == BattleRushOrigin.Friend
            ? request.MaximumErrors ?? activeConfiguration?.MaximumErrors ?? 3
            : activeConfiguration?.MaximumErrors ?? 3;
        // Legacy Battle Rush draws from the ordinary difficulty queues and excludes
        // exercises already completed by either participant.
        var candidates = await LoadEligibleBattlePuzzlesAsync(userId, request.OpponentUserId, difficulty, ct);
        // Legacy reduces the objective to the synchronized unseen set instead of
        // rejecting a valid challenge merely because it contains fewer exercises.
        var configuration = BattleRushConfiguration.CreateForAvailableExercises(
            durationMinutes,
            requestedExercises,
            maximumErrors,
            candidates.Count,
            clock.UtcNow);
        var battle = BattleRush.Create(userId, request.OpponentUserId, difficulty, origin, configuration, clock.UtcNow, request.CommandId);
        db.BattleRushes.Add(battle);
        var exposure = await LoadBattlePuzzleExposureAsync(userId, request.OpponentUserId, ct);
        foreach (var (puzzleId, index) in SelectBalancedPuzzles(candidates, exposure, configuration.TargetExercises, battle.Id).Select((puzzleId, index) => (puzzleId, index)))
            db.BattleRushPuzzles.Add(BattleRushPuzzle.Create(battle.Id, puzzleId, index));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        var result = await LoadBattleAsync(battle.Id, userId, ct);
        return (result, true);
    }

    private static bool IsDuplicateBattleCreationCommand(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("IX_BattleRushes_ChallengerUserId_CommandId", StringComparison.OrdinalIgnoreCase) == true;

    public async Task<BattleRushDto> AcceptBattleAsync(Guid battleId, Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        var battle = await db.BattleRushes.SingleOrDefaultAsync(item => item.Id == battleId, ct)
            ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
        if (battle.Status == BattleRushStatus.Running && battle.OpponentUserId == userId)
            return await LoadBattleAsync(battleId, userId, ct);
        try
        {
            // Legacy releases both clients after a short shared countdown. The
            // durable server timestamp, not browser time, is the authority.
            battle.Start(userId, clock.UtcNow.AddSeconds(3));
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await db.BattleRushes.AsNoTracking().SingleOrDefaultAsync(item => item.Id == battleId, ct)
                ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
            if (durable.Status == BattleRushStatus.Running && durable.OpponentUserId == userId)
                return await LoadBattleAsync(battleId, userId, ct);
            if (durable.Status is BattleRushStatus.Cancelled or BattleRushStatus.Finished)
                throw new DomainException("battle_rush.cannot_start", "Only a pending battle can be started.");
            throw new DomainException("battle_rush.concurrent_update", "The battle changed while it was being accepted.");
        }
        var result = await LoadBattleAsync(battleId, userId, ct);
        await PublishBattleUpdatedAsync(result, ct);
        return result;
    }

    public async Task<BattleRushDto> CancelBattleAsync(Guid battleId, Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        var battle = await db.BattleRushes.SingleOrDefaultAsync(item => item.Id == battleId, ct)
            ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
        try
        {
            battle.Cancel(userId, clock.UtcNow);
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            var durable = await db.BattleRushes.AsNoTracking().SingleOrDefaultAsync(item => item.Id == battleId, ct)
                ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
            if (durable.Status == BattleRushStatus.Cancelled)
                return await LoadBattleAsync(battleId, userId, ct);
            if (durable.Status is BattleRushStatus.Running or BattleRushStatus.Finished)
                throw new DomainException("battle_rush.cannot_cancel", "Only a pending battle can be cancelled.");
            throw new DomainException("battle_rush.concurrent_update", "The battle changed while it was being cancelled.");
        }
        var result = await LoadBattleAsync(battleId, userId, ct);
        await PublishBattleUpdatedAsync(result, ct);
        return result;
    }

    public Task<BattleRushAttemptResultDto> SubmitBattleAttemptAsync(Guid battleId, SubmitBattleRushAttemptRequest request, Guid userId, CancellationToken ct) =>
        SubmitBattleAttemptWithRecoveryAsync(battleId, request, userId, ct);

    private async Task<BattleRushAttemptResultDto> SubmitBattleAttemptWithRecoveryAsync(Guid battleId, SubmitBattleRushAttemptRequest request, Guid userId, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            try
            {
                return await SubmitBattleAttemptCoreAsync(battleId, request, userId, ct);
            }
            catch (DbUpdateException exception) when (IsDuplicateBattleAttempt(exception))
            {
                db.ChangeTracker.Clear();
                var persisted = await FindSubmittedBattleAttemptAsync(battleId, request.PuzzleId, userId, ct);
                if (persisted is not null) return persisted;
                throw new DomainException("battle_rush.concurrent_update", "The battle changed while the attempt was being recorded.");
            }
            catch (DbUpdateConcurrencyException) when (attempt < maximumAttempts)
            {
                db.ChangeTracker.Clear();
                var persisted = await FindSubmittedBattleAttemptAsync(battleId, request.PuzzleId, userId, ct);
                if (persisted is not null) return persisted;
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
            catch (Exception exception) when (db.Database.IsSqlServer() && FindSqlException(exception)?.Number == 1205 && attempt < maximumAttempts)
            {
                db.ChangeTracker.Clear();
                var persisted = await FindSubmittedBattleAttemptAsync(battleId, request.PuzzleId, userId, ct);
                if (persisted is not null) return persisted;
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }

        throw new DomainException("battle_rush.concurrent_update", "The battle changed while the attempt was being recorded.");
    }

    private async Task<BattleRushAttemptResultDto> SubmitBattleAttemptCoreAsync(Guid battleId, SubmitBattleRushAttemptRequest request, Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var battle = await db.BattleRushes.SingleOrDefaultAsync(item => item.Id == battleId, ct)
            ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
        var puzzleLink = await db.BattleRushPuzzles.AsNoTracking().SingleOrDefaultAsync(item => item.BattleRushId == battleId && item.PuzzleId == request.PuzzleId, ct);
        if (puzzleLink is null) throw new DomainException("battle_rush.puzzle_not_found", "The puzzle does not belong to this battle.");
        if (await db.BattleRushAttempts.AsNoTracking().AnyAsync(item => item.BattleRushId == battleId && item.UserId == userId && item.PuzzleId == request.PuzzleId, ct))
            throw new DomainException("battle_rush.puzzle_already_answered", "This battle puzzle was already answered.");
        var completedPuzzles = await db.BattleRushAttempts.AsNoTracking()
            .CountAsync(item => item.BattleRushId == battleId && item.UserId == userId, ct);
        if (puzzleLink.SortOrder != completedPuzzles)
            throw new DomainException("battle_rush.puzzle_out_of_sequence", "The next Battle Rush puzzle must be answered first.");
        var puzzle = await db.Puzzles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == request.PuzzleId && item.Status == PublicationStatus.Active, ct)
            ?? throw new DomainException("battle_rush.puzzle_not_found", "The puzzle was not found.");
        var expected = string.IsNullOrWhiteSpace(puzzle.SolutionMoves) ? puzzle.FinalMove : puzzle.SolutionMoves;
        var isCorrect = TrainingPuzzleAttempt.Normalize(request.Answer) == TrainingPuzzleAttempt.Normalize(expected);
        var now = clock.UtcNow;
        battle.RecordAnswer(userId, isCorrect, now);
        var attempt = BattleRushAttempt.Create(battleId, request.PuzzleId, userId, request.Answer, isCorrect, now);
        db.BattleRushAttempts.Add(attempt);
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        var result = new BattleRushAttemptResultDto(await LoadBattleAsync(battleId, userId, ct), request.PuzzleId, isCorrect, attempt.SubmittedAtUtc);
        await PublishBattleUpdatedAsync(result.Battle, ct);
        return result;
    }

    private async Task<BattleRushAttemptResultDto?> FindSubmittedBattleAttemptAsync(Guid battleId, Guid puzzleId, Guid userId, CancellationToken ct)
    {
        var attempt = await db.BattleRushAttempts.AsNoTracking().SingleOrDefaultAsync(item => item.BattleRushId == battleId && item.PuzzleId == puzzleId && item.UserId == userId, ct);
        return attempt is null ? null : new BattleRushAttemptResultDto(await LoadBattleAsync(battleId, userId, ct), puzzleId, attempt.IsCorrect, attempt.SubmittedAtUtc);
    }

    private static bool IsDuplicateBattleAttempt(DbUpdateException exception) =>
        exception.ToString().Contains("IX_BattleRushAttempts_BattleRushId_UserId_PuzzleId", StringComparison.OrdinalIgnoreCase);

    public async Task<int> ExpireBattlesAsync(CancellationToken ct)
    {
        var now = clock.UtcNow;
        var running = await db.BattleRushes.Where(item => item.Status == BattleRushStatus.Running && item.EndsAtUtc <= now).ToListAsync(ct);
        foreach (var battle in running) battle.FinishIfExpired(now);
        if (running.Count > 0)
        {
            await db.SaveChangesAsync(ct);
            foreach (var battle in running)
                await PublishBattleUpdatedAsync(await LoadBattleAsync(battle.Id, battle.ChallengerUserId, ct), ct);
        }
        return running.Count;
    }

    public async Task<IReadOnlyCollection<RushDto>> ListRushesAsync(Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        // A recovered host must settle elapsed sessions before exposing them again.
        await ExpireRushesAsync(ct);
        var ids = await db.RushSessions.AsNoTracking().Where(item => item.UserId == userId).OrderByDescending(item => item.CreatedAtUtc).Select(item => item.Id).ToArrayAsync(ct);
        var result = new List<RushDto>(ids.Length);
        foreach (var id in ids) result.Add(await LoadRushAsync(id, userId, ct));
        return result;
    }

    public async Task<RushRecordDto?> GetRushRecordAsync(Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        return await db.RushSessions.AsNoTracking().Where(item => item.UserId == userId && item.Status == RushStatus.Finished && item.FinishedAtUtc != null)
            .OrderByDescending(item => item.CorrectAnswers).ThenBy(item => item.Errors).ThenByDescending(item => item.FinishedAtUtc)
            .Select(item => new RushRecordDto(item.Id, item.Difficulty.ToString(), item.CorrectAnswers, item.Errors, item.TargetExercises, item.DurationMinutes, item.FinishedAtUtc!.Value)).FirstOrDefaultAsync(ct);
    }

    public async Task<RushDto> CreateRushAsync(CreateRushRequest request, Guid userId, CancellationToken ct)
    {
        try { return await RetrySqlDeadlockAsync(() => CreateRushCoreAsync(request, userId, ct), ct); }
        catch (DbUpdateException exception) when (request.CommandId.HasValue && IsDuplicateRushCreationCommand(exception))
        {
            db.ChangeTracker.Clear();
            var existing = await db.RushSessions.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == userId && item.CommandId == request.CommandId, ct);
            if (existing is null) throw;
            return await LoadRushAsync(existing.Id, userId, ct);
        }
    }

    private async Task<RushDto> CreateRushCoreAsync(CreateRushRequest request, Guid userId, CancellationToken ct)
    {
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        await EnsureActiveUserAsync(userId, ct);
        if (request.CommandId is Guid commandId)
        {
            var existing = await db.RushSessions.AsNoTracking().SingleOrDefaultAsync(item => item.UserId == userId && item.CommandId == commandId, ct);
            if (existing is not null) { if (transaction is not null) await transaction.CommitAsync(ct); return await LoadRushAsync(existing.Id, userId, ct); }
        }
        if (!Enum.TryParse<BattleRushDifficulty>(request.Difficulty, true, out var difficulty) ||
            (!string.IsNullOrWhiteSpace(request.Mode) && !Enum.TryParse<RushMode>(request.Mode, true, out _)))
            throw new DomainException("rush.invalid_request", "Rush difficulty or mode is invalid.");
        var mode = string.IsNullOrWhiteSpace(request.Mode) ? RushMode.Time : Enum.Parse<RushMode>(request.Mode, true);
        // Legacy Rush uses the same difficulty catalogue as regular exercises;
        // imported data deliberately remains Mode = Normal. Its individual mode
        // does not depend on the optional Battle Rush administration row: the
        // player supplies the duration, legacy fixes three lives and the active
        // exercise set determines the attainable target.
        var candidates = await LoadActiveModePuzzlesAsync("Normal", difficulty, ct);
        if (candidates.Count == 0)
            throw new DomainException("rush.insufficient_puzzles", "There are no active Rush puzzles for the selected difficulty.");
        var optionalDefaults = await db.BattleRushConfigurations.AsNoTracking().SingleOrDefaultAsync(item => item.IsActive, ct);
        var durationMinutes = request.DurationMinutes ?? optionalDefaults?.DurationMinutes ?? 5;
        var targetExercises = Math.Min(optionalDefaults?.TargetExercises ?? 30, candidates.Count);
        var maximumErrors = optionalDefaults?.MaximumErrors ?? 3;
        var rush = RushSession.Start(userId, difficulty, mode, durationMinutes, targetExercises, maximumErrors, clock.UtcNow, request.CommandId);
        db.RushSessions.Add(rush);
        var exposure = await LoadRushPuzzleExposureAsync(userId, ct);
        foreach (var (puzzleId, index) in SelectBalancedPuzzles(candidates, exposure, targetExercises, rush.Id).Select((puzzleId, index) => (puzzleId, index))) db.RushPuzzles.Add(RushPuzzle.Create(rush.Id, puzzleId, index));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return await LoadRushAsync(rush.Id, userId, ct);
    }

    private static bool IsDuplicateRushCreationCommand(DbUpdateException exception) => exception.InnerException?.Message.Contains("IX_RushSessions_UserId_CommandId", StringComparison.OrdinalIgnoreCase) == true;

    public Task<RushAttemptResultDto> SubmitRushAttemptAsync(Guid rushId, SubmitRushAttemptRequest request, Guid userId, CancellationToken ct) =>
        SubmitRushAttemptWithRecoveryAsync(rushId, request, userId, ct);

    private async Task<RushAttemptResultDto> SubmitRushAttemptWithRecoveryAsync(Guid rushId, SubmitRushAttemptRequest request, Guid userId, CancellationToken ct)
    {
        const int maximumAttempts = 3;
        for (var attempt = 1; attempt <= maximumAttempts; attempt++)
        {
            try
            {
                return await SubmitRushAttemptCoreAsync(rushId, request, userId, ct);
            }
            catch (DbUpdateException exception) when (IsDuplicateRushAttempt(exception))
            {
                db.ChangeTracker.Clear();
                var persisted = await FindSubmittedRushAttemptAsync(rushId, request.PuzzleId, userId, ct);
                if (persisted is not null) return persisted;
                throw new DomainException("rush.concurrent_update", "The Rush changed while the attempt was being recorded.");
            }
            catch (DbUpdateConcurrencyException) when (attempt < maximumAttempts)
            {
                db.ChangeTracker.Clear();
                var persisted = await FindSubmittedRushAttemptAsync(rushId, request.PuzzleId, userId, ct);
                if (persisted is not null) return persisted;
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
            catch (Exception exception) when (db.Database.IsSqlServer() && FindSqlException(exception)?.Number == 1205 && attempt < maximumAttempts)
            {
                db.ChangeTracker.Clear();
                var persisted = await FindSubmittedRushAttemptAsync(rushId, request.PuzzleId, userId, ct);
                if (persisted is not null) return persisted;
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), ct);
            }
        }

        throw new DomainException("rush.concurrent_update", "The Rush changed while the attempt was being recorded.");
    }

    private async Task<RushAttemptResultDto> SubmitRushAttemptCoreAsync(Guid rushId, SubmitRushAttemptRequest request, Guid userId, CancellationToken ct)
    {
        await EnsureActiveUserAsync(userId, ct);
        await using var transaction = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
        var rush = await db.RushSessions.SingleOrDefaultAsync(item => item.Id == rushId && item.UserId == userId, ct) ?? throw new DomainException("rush.not_found", "Rush was not found.");
        var puzzleLink = await db.RushPuzzles.AsNoTracking().SingleOrDefaultAsync(item => item.RushSessionId == rushId && item.PuzzleId == request.PuzzleId, ct);
        if (puzzleLink is null) throw new DomainException("rush.puzzle_not_found", "The puzzle does not belong to this Rush.");
        if (await db.RushAttempts.AsNoTracking().AnyAsync(item => item.RushSessionId == rushId && item.PuzzleId == request.PuzzleId, ct)) throw new DomainException("rush.puzzle_already_answered", "This Rush puzzle was already answered.");
        var completedPuzzles = await db.RushAttempts.AsNoTracking().CountAsync(item => item.RushSessionId == rushId, ct);
        if (puzzleLink.SortOrder != completedPuzzles)
            throw new DomainException("rush.puzzle_out_of_sequence", "The next Rush puzzle must be answered first.");
        var puzzle = await db.Puzzles.AsNoTracking().SingleOrDefaultAsync(item => item.Id == request.PuzzleId && item.Status == PublicationStatus.Active, ct) ?? throw new DomainException("rush.puzzle_not_found", "The puzzle was not found.");
        var expected = string.IsNullOrWhiteSpace(puzzle.SolutionMoves) ? puzzle.FinalMove : puzzle.SolutionMoves;
        var correct = TrainingPuzzleAttempt.Normalize(request.Answer) == TrainingPuzzleAttempt.Normalize(expected);
        var now = clock.UtcNow;
        rush.Record(correct, now);
        db.RushAttempts.Add(RushAttempt.Create(rushId, puzzle.Id, request.Answer, correct, now));
        await db.SaveChangesAsync(ct);
        if (transaction is not null) await transaction.CommitAsync(ct);
        return new RushAttemptResultDto(await LoadRushAsync(rushId, userId, ct), puzzle.Id, correct, now);
    }

    private async Task<RushAttemptResultDto?> FindSubmittedRushAttemptAsync(Guid rushId, Guid puzzleId, Guid userId, CancellationToken ct)
    {
        var attempt = await db.RushAttempts.AsNoTracking().SingleOrDefaultAsync(item => item.RushSessionId == rushId && item.PuzzleId == puzzleId, ct);
        return attempt is null ? null : new RushAttemptResultDto(await LoadRushAsync(rushId, userId, ct), puzzleId, attempt.IsCorrect, attempt.SubmittedAtUtc);
    }

    private static bool IsDuplicateRushAttempt(DbUpdateException exception) =>
        exception.ToString().Contains("IX_RushAttempts_RushSessionId_PuzzleId", StringComparison.OrdinalIgnoreCase);

    private async Task<IReadOnlyList<PuzzleSelection>> LoadActiveModePuzzlesAsync(string mode, BattleRushDifficulty difficulty, CancellationToken ct) =>
        await (from puzzle in db.Puzzles.AsNoTracking()
               join topic in db.PuzzleTopics.AsNoTracking() on puzzle.TopicId equals topic.Id
               where puzzle.Status == PublicationStatus.Active && topic.Status == PublicationStatus.Active && puzzle.Mode == mode && puzzle.Difficulty == difficulty
               select new PuzzleSelection(puzzle.Id, puzzle.TopicId, topic.SortOrder, puzzle.SortOrder, puzzle.Name))
            .ToArrayAsync(ct);

    private async Task<IReadOnlyList<PuzzleSelection>> LoadEligibleBattlePuzzlesAsync(Guid challengerUserId, Guid opponentUserId, BattleRushDifficulty difficulty, CancellationToken ct) =>
        await (from puzzle in db.Puzzles.AsNoTracking()
               join topic in db.PuzzleTopics.AsNoTracking() on puzzle.TopicId equals topic.Id
               where puzzle.Status == PublicationStatus.Active && topic.Status == PublicationStatus.Active &&
                     puzzle.Mode == "Normal" && puzzle.Difficulty == difficulty &&
                     !db.TrainingPuzzleAttempts.AsNoTracking().Any(attempt => attempt.PuzzleId == puzzle.Id && (attempt.UserId == challengerUserId || attempt.UserId == opponentUserId))
               select new PuzzleSelection(puzzle.Id, puzzle.TopicId, topic.SortOrder, puzzle.SortOrder, puzzle.Name))
            .ToArrayAsync(ct);

    private async Task<Dictionary<Guid, int>> LoadRushPuzzleExposureAsync(Guid userId, CancellationToken ct) =>
        await (from link in db.RushPuzzles.AsNoTracking()
               join rush in db.RushSessions.AsNoTracking() on link.RushSessionId equals rush.Id
               where rush.UserId == userId
               group link by link.PuzzleId into grouping
               select new { PuzzleId = grouping.Key, Count = grouping.Count() })
            .ToDictionaryAsync(item => item.PuzzleId, item => item.Count, ct);

    private async Task<Dictionary<Guid, int>> LoadBattlePuzzleExposureAsync(Guid firstUserId, Guid secondUserId, CancellationToken ct) =>
        await (from link in db.BattleRushPuzzles.AsNoTracking()
               join battle in db.BattleRushes.AsNoTracking() on link.BattleRushId equals battle.Id
               where battle.ChallengerUserId == firstUserId || battle.OpponentUserId == firstUserId || battle.ChallengerUserId == secondUserId || battle.OpponentUserId == secondUserId
               group link by link.PuzzleId into grouping
               select new { PuzzleId = grouping.Key, Count = grouping.Count() })
            .ToDictionaryAsync(item => item.PuzzleId, item => item.Count, ct);

    private static List<Guid> SelectBalancedPuzzles(IReadOnlyList<PuzzleSelection> candidates, IReadOnlyDictionary<Guid, int> exposure, int target, Guid selectionId)
    {
        var remaining = candidates.ToList();
        var topicSelections = new Dictionary<Guid, int>();
        var selected = new List<Guid>(target);
        while (selected.Count < target)
        {
            var minimumExposure = remaining.Min(item => exposure.GetValueOrDefault(item.Id));
            var leastExposed = remaining.Where(item => exposure.GetValueOrDefault(item.Id) == minimumExposure).ToArray();
            var minimumTopicSelections = leastExposed.Min(item => topicSelections.GetValueOrDefault(item.TopicId));
            var chosen = leastExposed
                .Where(item => topicSelections.GetValueOrDefault(item.TopicId) == minimumTopicSelections)
                .OrderBy(item => StableSelectionKey(selectionId, item.Id), StringComparer.Ordinal)
                .ThenBy(item => item.TopicSortOrder).ThenBy(item => item.SortOrder).ThenBy(item => item.Name, StringComparer.Ordinal)
                .First();
            selected.Add(chosen.Id);
            topicSelections[chosen.TopicId] = topicSelections.GetValueOrDefault(chosen.TopicId) + 1;
            remaining.Remove(chosen);
        }
        return selected;
    }

    private static string StableSelectionKey(Guid selectionId, Guid puzzleId) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{selectionId:N}:{puzzleId:N}")));

    private sealed record PuzzleSelection(Guid Id, Guid TopicId, int TopicSortOrder, int SortOrder, string Name);

    public async Task<int> ExpireRushesAsync(CancellationToken ct)
    {
        var running = await db.RushSessions.Where(item => item.Status == RushStatus.Running && item.EndsAtUtc <= clock.UtcNow).ToListAsync(ct);
        foreach (var rush in running) rush.FinishIfExpired(clock.UtcNow);
        if (running.Count > 0) await db.SaveChangesAsync(ct);
        return running.Count;
    }

    private static bool IsDuplicateActiveBattleRushConfiguration(DbUpdateException exception) =>
        exception.ToString().Contains("IX_BattleRushConfigurations_IsActive", StringComparison.OrdinalIgnoreCase);

    private static BattleRushConfigurationDto Map(BattleRushConfiguration item) => new(item.Id, item.DurationMinutes, item.TargetExercises, item.MaximumErrors, item.IsActive, item.UpdatedAtUtc, item.Revision);

    private async Task<RushDto> LoadRushAsync(Guid rushId, Guid actorUserId, CancellationToken ct)
    {
        var rush = await db.RushSessions.AsNoTracking().SingleOrDefaultAsync(item => item.Id == rushId && item.UserId == actorUserId, ct) ?? throw new DomainException("rush.not_found", "Rush was not found.");
        var puzzles = await (from link in db.RushPuzzles.AsNoTracking() join puzzle in db.Puzzles.AsNoTracking() on link.PuzzleId equals puzzle.Id join topic in db.PuzzleTopics.AsNoTracking() on puzzle.TopicId equals topic.Id where link.RushSessionId == rushId orderby link.SortOrder select new RushPuzzleDto(puzzle.Id, topic.Name, puzzle.Code, puzzle.Name, puzzle.Description, puzzle.Fen, puzzle.InitialMove, puzzle.Hint, link.SortOrder)).ToArrayAsync(ct);
        return new RushDto(rush.Id, rush.Difficulty.ToString(), rush.Mode.ToString(), rush.Status.ToString(), rush.DurationMinutes, rush.TargetExercises, rush.MaximumErrors, rush.CorrectAnswers, rush.Errors, rush.StartedAtUtc, rush.EndsAtUtc, rush.FinishedAtUtc, puzzles);
    }

    private async Task<BattleRushDto> LoadBattleAsync(Guid battleId, Guid actorUserId, CancellationToken ct)
    {
        var battle = await db.BattleRushes.AsNoTracking().SingleOrDefaultAsync(item => item.Id == battleId, ct)
            ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
        if (battle.ChallengerUserId != actorUserId && battle.OpponentUserId != actorUserId)
            throw new DomainException("battle_rush.access_denied", "Only a battle participant may view this battle.");
        var puzzles = await (from link in db.BattleRushPuzzles.AsNoTracking()
                             join puzzle in db.Puzzles.AsNoTracking() on link.PuzzleId equals puzzle.Id
                             join topic in db.PuzzleTopics.AsNoTracking() on puzzle.TopicId equals topic.Id
                             where link.BattleRushId == battleId
                             orderby link.SortOrder
                             select new BattleRushPuzzleDto(puzzle.Id, topic.Name, puzzle.Code, puzzle.Name, puzzle.Description, puzzle.Fen, puzzle.InitialMove, puzzle.Hint, link.SortOrder)).ToArrayAsync(ct);
        return new BattleRushDto(battle.Id, battle.ChallengerUserId, battle.OpponentUserId, battle.Difficulty.ToString(), battle.Origin.ToString(), battle.Status.ToString(), battle.DurationMinutes, battle.TargetExercises, battle.MaximumErrors, battle.CreatedAtUtc, battle.StartedAtUtc, battle.EndsAtUtc, battle.FinishedAtUtc, battle.WinnerUserId, battle.ChallengerCorrectAnswers, battle.OpponentCorrectAnswers, battle.ChallengerErrors, battle.OpponentErrors, puzzles);
    }

    private async Task<AdminBattleRushDto> LoadBattleForAdministrationAsync(Guid battleId, CancellationToken ct)
    {
        var row = await (from battle in db.BattleRushes.AsNoTracking()
                         join challenger in db.Users.AsNoTracking() on battle.ChallengerUserId equals challenger.Id
                         join opponent in db.Users.AsNoTracking() on battle.OpponentUserId equals opponent.Id
                         where battle.Id == battleId
                         select new { Battle = battle, ChallengerName = challenger.DisplayName, OpponentName = opponent.DisplayName }).SingleOrDefaultAsync(ct)
                  ?? throw new DomainException("battle_rush.not_found", "The battle was not found.");
        var attemptCount = await db.BattleRushAttempts.AsNoTracking().CountAsync(attempt => attempt.BattleRushId == battleId, ct);
        return MapAdminBattle(row.Battle, row.ChallengerName, row.OpponentName, attemptCount);
    }

    private static AdminBattleRushDto MapAdminBattle(BattleRush battle, string challengerName, string opponentName, int attemptCount) => new(
        battle.Id, challengerName, opponentName, battle.Difficulty.ToString(), battle.Origin.ToString(), battle.Status.ToString(),
        battle.DurationMinutes, battle.TargetExercises, battle.MaximumErrors, battle.CreatedAtUtc, battle.StartedAtUtc, battle.EndsAtUtc, battle.FinishedAtUtc,
        battle.WinnerUserId, battle.ChallengerCorrectAnswers, battle.OpponentCorrectAnswers, battle.ChallengerErrors, battle.OpponentErrors, attemptCount);

    private Task PublishBattleUpdatedAsync(BattleRushDto battle, CancellationToken ct) => realtime?.PublishBattleUpdatedAsync(battle, ct) ?? Task.CompletedTask;
}
