using Chess.Domain.Common;
using Chess.Domain.Games;

namespace Chess.Domain.Tests.Games;

public sealed class GameTests
{
    [Fact]
    public void RecordValidatedMove_RejectsStalePly()
    {
        var white = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => game.RecordValidatedMove(
            Guid.NewGuid(),
            white,
            2,
            "e2",
            "e4",
            null,
            "e4",
            "after",
            "1. e4",
            DateTimeOffset.UtcNow));

        Assert.Equal("game.ply_conflict", error.Code);
    }

    [Fact]
    public void Create_PreservesTheCanonicalInitialFenForReplay()
    {
        const string initialFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        var game = Game.Create(Guid.NewGuid(), Guid.NewGuid(), "standard", "10+0", 600_000, initialFen, DateTimeOffset.UtcNow);

        Assert.Equal(initialFen, game.InitialFen);
        Assert.Equal(initialFen, game.CurrentFen);
    }

    [Fact]
    public void RecordValidatedMove_TreatsCommandIdAsIdempotent()
    {
        var white = Guid.NewGuid();
        var commandId = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        game.RecordValidatedMove(commandId, white, 0, "e2", "e4", null, "e4", "after", "1. e4", DateTimeOffset.UtcNow);
        game.RecordValidatedMove(commandId, white, 0, "e2", "e4", null, "e4", "after", "1. e4", DateTimeOffset.UtcNow);

        Assert.Single(game.Moves);
        Assert.Equal(1, game.ExpectedPly);
    }

    [Fact]
    public void RecordValidatedMove_RejectsReusedCommandForDifferentMove()
    {
        var white = Guid.NewGuid();
        var commandId = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);
        game.RecordValidatedMove(commandId, white, 0, "e2", "e4", null, "e4", "after", "1. e4", DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => game.RecordValidatedMove(
            commandId, white, 0, "d2", "d4", null, "d4", "after", "1. d4", DateTimeOffset.UtcNow));

        Assert.Equal("game.command_conflict", error.Code);
        Assert.Single(game.Moves);
        Assert.Equal(1, game.ExpectedPly);
    }

    [Fact]
    public void RecordValidatedMove_RejectsPlayerMovingOutOfTurn()
    {
        var black = Guid.NewGuid();
        var game = Game.Create(Guid.NewGuid(), black, "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => game.RecordValidatedMove(
            Guid.NewGuid(), black, 0, "e7", "e5", null, "e5", "after", "1... e5", DateTimeOffset.UtcNow));

        Assert.Equal("game.wrong_turn", error.Code);
    }

    [Fact]
    public void RecordValidatedMove_FinishesGameWithResult()
    {
        var white = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        game.RecordValidatedMove(
            Guid.NewGuid(), white, 0, "g6", "g7", null, "Qg7#", "after", "1. Qg7#", DateTimeOffset.UtcNow, true, "1-0");

        Assert.Equal(GameStatus.Finished, game.Status);
        Assert.Equal("1-0", game.Result);
        Assert.Equal("RuleBased", game.TerminationReason);
        Assert.NotNull(game.FinishedAtUtc);
    }

    [Fact]
    public void ExpireClockIfNeeded_FinishesWhenSideToMoveRunsOutOfTime()
    {
        var started = DateTimeOffset.UtcNow;
        var game = Game.Create(Guid.NewGuid(), Guid.NewGuid(), "standard", "1+0", 1_000, "initial", started);

        var expired = game.ExpireClockIfNeeded(started.AddSeconds(2));

        Assert.True(expired);
        Assert.Equal(GameStatus.Finished, game.Status);
        Assert.Equal("0-1", game.Result);
        Assert.Equal("Timeout", game.TerminationReason);
        Assert.Equal(0, game.WhiteTimeMs);
    }

    [Fact]
    public void Resign_EndsGameWithWinForOpponent()
    {
        var white = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        game.Resign(white, DateTimeOffset.UtcNow);

        Assert.Equal(GameStatus.Finished, game.Status);
        Assert.Equal("0-1", game.Result);
        Assert.Equal("Resignation", game.TerminationReason);
        Assert.NotNull(game.FinishedAtUtc);
    }

    [Fact]
    public void CancelBeforeFirstMove_IsIdempotentAndDoesNotAssignAResult()
    {
        var game = Game.Create(Guid.NewGuid(), Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        game.CancelBeforeFirstMove(DateTimeOffset.UtcNow);
        game.CancelBeforeFirstMove(DateTimeOffset.UtcNow);

        Assert.Equal(GameStatus.Cancelled, game.Status);
        Assert.Null(game.Result);
        Assert.Equal("Cancelled", game.TerminationReason);
        Assert.NotNull(game.FinishedAtUtc);
    }

    [Fact]
    public void CancelBeforeFirstMove_RejectsAStartedGame()
    {
        var white = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);
        game.RecordValidatedMove(Guid.NewGuid(), white, 0, "e2", "e4", null, "e4", "after", "1. e4", DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => game.CancelBeforeFirstMove(DateTimeOffset.UtcNow));

        Assert.Equal("game.cancel_after_move", error.Code);
    }

    [Fact]
    public void PauseClock_FreezesTimeAndResumeExcludesThePausedInterval()
    {
        var started = DateTimeOffset.UtcNow;
        var game = Game.Create(Guid.NewGuid(), Guid.NewGuid(), "standard", "1+0", 60_000, "initial", started);

        game.PauseClock(started.AddSeconds(10));
        Assert.True(game.IsClockPaused);
        Assert.False(game.ExpireClockIfNeeded(started.AddHours(1)));
        Assert.Equal(50_000, game.WhiteTimeMs);

        game.ResumeClock(started.AddHours(1));
        Assert.False(game.IsClockPaused);
        Assert.False(game.ExpireClockIfNeeded(started.AddHours(1).AddSeconds(5)));
        Assert.Equal(45_000, game.WhiteTimeMs);
    }

    [Fact]
    public void ResolveAdministratively_PreservesMovesAndSetsTerminalResult()
    {
        var white = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);
        game.RecordValidatedMove(Guid.NewGuid(), white, 0, "e2", "e4", null, "e4", "after", "1. e4", DateTimeOffset.UtcNow);

        game.ResolveAdministratively("1/2-1/2", DateTimeOffset.UtcNow);

        Assert.Equal(GameStatus.Finished, game.Status);
        Assert.Equal("1/2-1/2", game.Result);
        Assert.Equal("AdministrativeResolution", game.TerminationReason);
        Assert.Single(game.Moves);
    }

    [Fact]
    public void DrawOffer_IsAcceptedOnlyByTheOpponentAndFinishesAsAnAgreement()
    {
        var white = Guid.NewGuid();
        var black = Guid.NewGuid();
        var game = Game.Create(white, black, "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        AdvanceFourPlies(game, white, black);

        game.OfferDraw(white, DateTimeOffset.UtcNow);

        Assert.Equal(white, game.DrawOfferByPlayerId);
        Assert.Throws<DomainException>(() => game.AcceptDraw(white, DateTimeOffset.UtcNow));
        game.AcceptDraw(black, DateTimeOffset.UtcNow);

        Assert.Equal(GameStatus.Finished, game.Status);
        Assert.Equal("1/2-1/2", game.Result);
        Assert.Equal("DrawAgreement", game.TerminationReason);
        Assert.Null(game.DrawOfferByPlayerId);
    }

    [Fact]
    public void DrawOffer_ExpiresWhenThePositionAdvances()
    {
        var white = Guid.NewGuid();
        var black = Guid.NewGuid();
        var game = Game.Create(white, black, "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        AdvanceFourPlies(game, white, black);
        game.OfferDraw(white, DateTimeOffset.UtcNow);
        game.RecordValidatedMove(Guid.NewGuid(), white, 4, "f1", "b5", null, "Bb5", "after-white", "1. e4 e5 2. Nf3 Nc6 3. Bb5", DateTimeOffset.UtcNow);

        Assert.Null(game.DrawOfferByPlayerId);
        Assert.Null(game.DrawOfferCreatedAtUtc);
    }

    [Fact]
    public void DrawOffer_CanBeWithdrawnOnlyByThePlayerWhoProposedIt()
    {
        var white = Guid.NewGuid();
        var black = Guid.NewGuid();
        var game = Game.Create(white, black, "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        AdvanceFourPlies(game, white, black);
        game.OfferDraw(white, DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => game.WithdrawDraw(black));
        Assert.Equal("game.draw_offer_not_owner", error.Code);

        game.WithdrawDraw(white);

        Assert.Null(game.DrawOfferByPlayerId);
        Assert.Null(game.DrawOfferCreatedAtUtc);
    }

    [Fact]
    public void DrawOffer_RequiresTwoMovesByEachPlayer()
    {
        var white = Guid.NewGuid();
        var game = Game.Create(white, Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => game.OfferDraw(white, DateTimeOffset.UtcNow));

        Assert.Equal("game.draw_offer_too_early", error.Code);
    }

    private static void AdvanceFourPlies(Game game, Guid white, Guid black)
    {
        game.RecordValidatedMove(Guid.NewGuid(), white, 0, "e2", "e4", null, "e4", "after-1", "1. e4", DateTimeOffset.UtcNow);
        game.RecordValidatedMove(Guid.NewGuid(), black, 1, "e7", "e5", null, "e5", "after-2", "1. e4 e5", DateTimeOffset.UtcNow);
        game.RecordValidatedMove(Guid.NewGuid(), white, 2, "g1", "f3", null, "Nf3", "after-3", "1. e4 e5 2. Nf3", DateTimeOffset.UtcNow);
        game.RecordValidatedMove(Guid.NewGuid(), black, 3, "b8", "c6", null, "Nc6", "after-4", "1. e4 e5 2. Nf3 Nc6", DateTimeOffset.UtcNow);
    }

    [Fact]
    public void Create_PreservesServerAssignedOriginAndRatedFlag()
    {
        var game = Game.Create(Guid.NewGuid(), Guid.NewGuid(), "standard", "10+0", 600_000, "initial", DateTimeOffset.UtcNow, origin: "Challenge", isRated: false);

        Assert.Equal("Challenge", game.Origin);
        Assert.False(game.IsRated);
    }
}
