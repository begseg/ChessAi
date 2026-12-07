using Chess.Domain.Backoffice;
using Chess.Domain.Training;

namespace Chess.Domain.Tests.Backoffice;

public sealed class BackofficeUpdateTests
{
    [Fact]
    public void GameTimeControlPreservesModeAndEnforcesLegacyBounds()
    {
        var now = DateTimeOffset.UtcNow;
        var mode = GameModeCatalog.Create("blitz", "Blitz", null, PublicationStatus.Active, now);
        var rhythm = GameTimeControlCatalog.Create(mode.Id, 5, 3, PublicationStatus.Active, now);

        rhythm.Update(10, 0, PublicationStatus.Archived, now.AddMinutes(1));

        Assert.Equal(mode.Id, rhythm.ModeId);
        Assert.Equal(10, rhythm.InitialMinutes);
        Assert.Equal(0, rhythm.IncrementSeconds);
        Assert.Equal(PublicationStatus.Archived, rhythm.Status);
        Assert.Equal("game_configuration.invalid_time_control", Assert.Throws<Chess.Domain.Common.DomainException>(() => rhythm.Update(0, 0, PublicationStatus.Active, now)).Code);
    }

    [Fact]
    public void Puzzle_PreservesOptionalInitialFen()
    {
        const string fen = "8/8/8/8/8/8/8/K6k w - - 0 1";

        var puzzle = Puzzle.Create(Guid.NewGuid(), "PZ-01", "Mate", null, 1, fen, "1. Ka2", "Ka2", "Ka2", null, "Normal", null, PublicationStatus.Active, DateTimeOffset.UtcNow);

        Assert.Equal(fen, puzzle.Fen);
    }

    [Fact]
    public void Puzzle_AllowsGuidedSequenceWithoutDuplicatedPgnOrInitialMove()
    {
        var puzzle = Puzzle.Create(Guid.NewGuid(), "PZ-SEQUENCE", "Secuencia", null, 1, null, "", "", "g1f3", "e2e4 e7e5 g1f3", "Normal", null, PublicationStatus.Active, DateTimeOffset.UtcNow);

        Assert.Equal(string.Empty, puzzle.Pgn);
        Assert.Equal(string.Empty, puzzle.InitialMove);
        Assert.Equal("e2e4 e7e5 g1f3", puzzle.SolutionMoves);
        Assert.Equal("g1f3", puzzle.FinalMove);
    }

    [Fact]
    public void Puzzle_UpdatesChessConfigurationWithoutChangingItsIdentity()
    {
        var puzzle = Puzzle.Create(Guid.NewGuid(), "PZ-02", "Mate", null, 1, null, "1. Ka2", "Ka2", "Ka2", null, "Normal", null, PublicationStatus.Active, DateTimeOffset.UtcNow);
        var id = puzzle.Id;

        puzzle.UpdateConfiguration(2, "8/8/8/8/8/8/8/K6k w - - 0 1", "1. Ka2 Kh2", "Ka2", "Kh2", "Ka2 Kh2", "Secuencia", "Continúa.");

        Assert.Equal(id, puzzle.Id);
        Assert.Equal(2, puzzle.SortOrder);
        Assert.Equal("Secuencia", puzzle.Mode);
        Assert.Equal("Continúa.", puzzle.Hint);
        Assert.Equal("Ka2 Kh2", puzzle.SolutionMoves);
        Assert.Equal(3, puzzle.MaximumAttempts);
    }

    [Fact]
    public void Puzzle_UpdatesAndValidatesItsAttemptLimit()
    {
        var puzzle = Puzzle.Create(Guid.NewGuid(), "PZ-03", "Mate", null, 1, null, "1. Ka2", "Ka2", "Ka2", null, "Normal", null, PublicationStatus.Active, DateTimeOffset.UtcNow, 2);

        puzzle.UpdateConfiguration(1, null, "1. Ka2", "Ka2", "Ka2", null, "Normal", null, 5);

        Assert.Equal(5, puzzle.MaximumAttempts);
        Assert.Throws<Chess.Domain.Common.DomainException>(() => puzzle.UpdateConfiguration(1, null, "1. Ka2", "Ka2", "Ka2", null, "Normal", null, 0));
    }

    [Fact]
    public void Puzzle_PersistsTheConfiguredTimedModeDifficulty()
    {
        var puzzle = Puzzle.Create(Guid.NewGuid(), "PZ-DIFFICULTY", "Nivel difícil", null, 1, null, "1. Ka2", "Ka2", "Ka2", null, "Rush", null, PublicationStatus.Active, DateTimeOffset.UtcNow, difficulty: BattleRushDifficulty.Hard);

        Assert.Equal(BattleRushDifficulty.Hard, puzzle.Difficulty);
        puzzle.UpdateConfiguration(1, null, "1. Ka2", "Ka2", "Ka2", null, "Rush", null, difficulty: BattleRushDifficulty.Easy);
        Assert.Equal(BattleRushDifficulty.Easy, puzzle.Difficulty);
    }

    [Fact]
    public void Updates_general_metadata_without_recreating_a_bot_category()
    {
        var category = BotCategory.Create("BOT-01", "Principiantes", "Inicial", null, 1, PublicationStatus.Active, DateTimeOffset.UtcNow);
        var id = category.Id;

        category.UpdateGeneral("BOT-01", "Nivel inicial", "Actualizado", PublicationStatus.Archived, DateTimeOffset.UtcNow);

        Assert.Equal(id, category.Id);
        Assert.Equal("Nivel inicial", category.Name);
        Assert.Equal(PublicationStatus.Archived, category.Status);
    }

    [Fact]
    public void Catalog_categories_update_their_sort_order_without_recreation()
    {
        var now = DateTimeOffset.UtcNow;
        var botCategory = BotCategory.Create("BOT-02", "Bots", null, null, 1, PublicationStatus.Active, now);
        var puzzleTopic = PuzzleTopic.Create("PUZ-01", "Táctica", null, 2, PublicationStatus.Active, now);
        var lessonCategory = LessonCategory.Create("LES-01", "Aperturas", null, 3, PublicationStatus.Active, now);

        botCategory.UpdateSortOrder(4);
        puzzleTopic.UpdateSortOrder(5);
        lessonCategory.UpdateSortOrder(6);

        Assert.Equal(4, botCategory.SortOrder);
        Assert.Equal(5, puzzleTopic.SortOrder);
        Assert.Equal(6, lessonCategory.SortOrder);
        Assert.Equal("backoffice.invalid_sort_order", Assert.Throws<Chess.Domain.Common.DomainException>(() => botCategory.UpdateSortOrder(-1)).Code);
    }

    [Fact]
    public void Catalog_media_is_updated_and_can_be_cleared()
    {
        var now = DateTimeOffset.UtcNow;
        var botCategory = BotCategory.Create("BOT-03", "Con imagen", null, null, 1, PublicationStatus.Active, now);
        var bot = BotProfile.Create(botCategory.Id, "BOT-03-A", "Motor", null, 1, 1200, "level: 1", 0, 0, PublicationStatus.Active, now);
        var topic = PuzzleTopic.Create("PUZ-02", "Tema", null, 1, PublicationStatus.Active, now);
        var lessonCategory = LessonCategory.Create("LES-02", "Lecciones", null, 1, PublicationStatus.Active, now);

        botCategory.UpdateImage("/assets/bot-category.png");
        bot.UpdateImage("/assets/bot.png");
        topic.UpdateIcon("/assets/topic.png");
        lessonCategory.UpdateMedia("/assets/lesson.png", "/assets/lesson.mp3");
        lessonCategory.UpdateMedia(string.Empty, string.Empty);

        Assert.Equal("/assets/bot-category.png", botCategory.ImageUrl);
        Assert.Equal("/assets/bot.png", bot.ImageUrl);
        Assert.Equal("/assets/topic.png", topic.IconUrl);
        Assert.Null(lessonCategory.IconUrl);
        Assert.Null(lessonCategory.AudioUrl);
    }

    [Fact]
    public void Bot_configuration_rejects_unsafe_or_out_of_range_engine_settings()
    {
        var category = BotCategory.Create("BOT-SAFE", "Seguros", null, null, 1, PublicationStatus.Active, DateTimeOffset.UtcNow);
        Assert.Equal("bot.invalid_configuration", Assert.Throws<Chess.Domain.Common.DomainException>(() => BotProfile.Create(category.Id, "BOT-SAFE-1", "Inseguro", null, 21, 1200, "level: 1; rm -rf", 0, 1, PublicationStatus.Active, DateTimeOffset.UtcNow)).Code);
    }

    [Fact]
    public void TournamentParticipant_WithdrawsOnlyOnce()
    {
        var participant = TournamentParticipant.Create(Guid.NewGuid(), Guid.NewGuid());

        participant.Withdraw();

        Assert.Equal(PublicationStatus.Archived, participant.Status);
        Assert.Throws<Chess.Domain.Common.DomainException>(() => participant.Withdraw());
    }

    [Fact]
    public void TournamentParticipant_ReactivatesTheArchivedRegistrationWithoutChangingItsIdentity()
    {
        var participant = TournamentParticipant.Create(Guid.NewGuid(), Guid.NewGuid());
        var participantId = participant.Id;
        participant.Withdraw();

        participant.Reactivate();
        participant.Reactivate();

        Assert.Equal(participantId, participant.Id);
        Assert.Equal(PublicationStatus.Active, participant.Status);
        Assert.False(participant.IsInArenaLobby);
        Assert.Null(participant.ArenaLobbyHeartbeatAtUtc);
    }

    [Fact]
    public void Tournament_UpdatesItsFullConfigurationBeforeItStarts()
    {
        var now = DateTimeOffset.UtcNow;
        var tournament = Tournament.Create("TRN-01", "Inicial", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");

        tournament.UpdateConfiguration(now.AddDays(3), now.AddDays(4), "Arena", "Rapid", "Standard", 900, 5, 5, 800, 2600, 4, 40, "Private");

        Assert.Equal("Arena", tournament.Type);
        Assert.Equal("Rapid", tournament.GameMode);
        Assert.Equal(900, tournament.InitialSeconds);
        Assert.Equal(5, tournament.IncrementSeconds);
        Assert.Equal(5, tournament.Rounds);
        Assert.Equal(800, tournament.MinimumRating);
        Assert.Equal(2600, tournament.MaximumRating);
        Assert.Equal(4, tournament.MinimumPlayers);
        Assert.Equal(40, tournament.MaximumPlayers);
        Assert.Equal("Private", tournament.Visibility);
    }

    [Fact]
    public void Tournament_PersistsLegacyParticipantAndArenaRuleConfiguration()
    {
        var now = DateTimeOffset.UtcNow;
        var tournament = Tournament.Create("TRN-LEGACY", "Configuración legacy", now.AddDays(1), now.AddDays(2), "Arena", "Rapid", "Standard", 600, 0, 5, 0, 3000, 2, 20, "Public", null, 3, 1, 0.5m, 5);

        tournament.UpdateConfiguration(now.AddDays(3), now.AddDays(4), "Arena", "Rapid", "Standard", 900, 2, 5, 100, 2800, 4, 32, "Public", null, 7, 2, 1.5m, 8);

        Assert.Equal(7, tournament.MinimumGames);
        Assert.Equal(2, tournament.MinimumStreak);
        Assert.Equal(1.5m, tournament.StreakIncrement);
        Assert.Equal(8, tournament.MaximumStreak);
    }

    [Fact]
    public void Tournament_RejectsAnInvalidLegacyStreakRange()
    {
        var now = DateTimeOffset.UtcNow;

        var exception = Assert.Throws<Chess.Domain.Common.DomainException>(() => Tournament.Create("TRN-RULES", "Reglas inválidas", now.AddDays(1), now.AddDays(2), "Arena", "Rapid", "Standard", 600, 0, 5, 0, 3000, 2, 20, "Public", null, 3, 5, 0.5m, 2));

        Assert.Equal("tournament.invalid_configuration", exception.Code);
    }

    [Fact]
    public void Tournament_RejectsConfigurationChangesAfterItStarts()
    {
        var now = DateTimeOffset.UtcNow;
        var tournament = Tournament.Create("TRN-02", "En curso", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");
        tournament.Start();

        var exception = Assert.Throws<Chess.Domain.Common.DomainException>(() => tournament.UpdateConfiguration(now.AddDays(3), now.AddDays(4), "Arena", "Rapid", "Standard", 900, 5, 5, 800, 2600, 4, 40, "Private"));

        Assert.Equal("tournament.cannot_reconfigure", exception.Code);
    }

    [Fact]
    public void Tournament_RejectsConfigurationChangesAfterCancellation()
    {
        var now = DateTimeOffset.UtcNow;
        var tournament = Tournament.Create("TRN-CANCELLED", "Cancelado", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");
        tournament.Cancel();

        var exception = Assert.Throws<Chess.Domain.Common.DomainException>(() => tournament.UpdateConfiguration(now.AddDays(3), now.AddDays(4), "Arena", "Rapid", "Standard", 900, 5, 5, 800, 2600, 4, 40, "Private"));

        Assert.Equal("tournament.cannot_reconfigure", exception.Code);
    }

    [Fact]
    public void Tournament_CancellationIsIdempotentBeforeStartAndRejectedAfterStart()
    {
        var now = DateTimeOffset.UtcNow;
        var scheduled = Tournament.Create("TRN-03", "Cancelable", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");

        scheduled.Cancel();
        scheduled.Cancel();

        Assert.Equal(TournamentStatus.Cancelled, scheduled.Status);
        var running = Tournament.Create("TRN-04", "En curso", now.AddDays(1), now.AddDays(2), "Swiss", "Standard", "Standard", 600, 0, 3, 0, 3000, 2, 20, "Public");
        running.Start();
        Assert.Equal("tournament.cannot_cancel", Assert.Throws<Chess.Domain.Common.DomainException>(() => running.Cancel()).Code);
    }
}
