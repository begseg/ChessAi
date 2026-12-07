using Chess.Domain.Common;

namespace Chess.Domain.Games;

public sealed class Game
{
    private readonly List<GameMove> _moves = [];

    private Game()
    {
    }

    public Guid Id { get; private set; }

    public Guid? RematchOfGameId { get; private set; }
    public Guid? CreationCommandId { get; private set; }

    public Guid WhitePlayerId { get; private set; }

    public Guid BlackPlayerId { get; private set; }

    public string Variant { get; private set; } = "standard";

    public string TimeControl { get; private set; } = "10+0";

    /// <summary>Server-assigned creation channel; never accepted as a client-controlled game result.</summary>
    public string Origin { get; private set; } = "Direct";
    public bool IsRated { get; private set; } = true;

    public GameStatus Status { get; private set; }

    public string CurrentFen { get; private set; } = string.Empty;

    public string InitialFen { get; private set; } = string.Empty;

    public string Pgn { get; private set; } = string.Empty;

    public int ExpectedPly { get; private set; }

    public long WhiteTimeMs { get; private set; }

    public long BlackTimeMs { get; private set; }
    public DateTimeOffset ClockStartedAtUtc { get; private set; }
    public bool IsClockPaused { get; private set; }
    public DateTimeOffset? ClockPausedAtUtc { get; private set; }

    public long Revision { get; private set; }

    public string? Result { get; private set; }

    /// <summary>Stable local reason for a terminal game state; never supplied by a client.</summary>
    public string? TerminationReason { get; private set; }

    /// <summary>One pending offer is sufficient; only the other participant may resolve it.</summary>
    public Guid? DrawOfferByPlayerId { get; private set; }
    public DateTimeOffset? DrawOfferCreatedAtUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? StartedAtUtc { get; private set; }

    public DateTimeOffset? FinishedAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<GameMove> Moves => _moves.AsReadOnly();

    public static Game Create(
        Guid whitePlayerId,
        Guid blackPlayerId,
        string variant,
        string timeControl,
        long initialTimeMs,
        string initialFen,
        DateTimeOffset now,
        Guid? rematchOfGameId = null,
        Guid? creationCommandId = null,
        string origin = "Direct",
        bool isRated = true)
    {
        if (whitePlayerId == blackPlayerId)
        {
            throw new DomainException("game.same_player", "A player cannot occupy both colors.");
        }

        return new Game
        {
            Id = Guid.NewGuid(),
            RematchOfGameId = rematchOfGameId,
            CreationCommandId = creationCommandId,
            WhitePlayerId = whitePlayerId,
            BlackPlayerId = blackPlayerId,
            Variant = variant,
            TimeControl = timeControl,
            Origin = origin,
            IsRated = isRated,
            Status = GameStatus.Active,
            InitialFen = initialFen,
            CurrentFen = initialFen,
            WhiteTimeMs = initialTimeMs,
            BlackTimeMs = initialTimeMs,
            ClockStartedAtUtc = now,
            CreatedAtUtc = now,
            StartedAtUtc = now,
            Revision = 1
        };
    }

    public void RecordValidatedMove(
        Guid commandId,
        Guid playerId,
        int expectedPly,
        string from,
        string to,
        string? promotion,
        string san,
        string fenAfter,
        string pgnAfter,
        DateTimeOffset now,
        bool isGameOver = false,
        string? result = null,
        long incrementMs = 0,
        string? terminationReason = null)
    {
        if (Status != GameStatus.Active)
        {
            throw new DomainException("game.not_active", "The game is not active.");
        }

        if (IsClockPaused)
        {
            throw new DomainException("game.clock_paused", "The game clock is paused by an administrator.");
        }

        if (playerId != WhitePlayerId && playerId != BlackPlayerId)
        {
            throw new DomainException("game.not_participant", "Only game participants may move.");
        }

        var existingCommand = _moves.FirstOrDefault(item => item.CommandId == commandId);
        if (existingCommand is not null)
        {
            if (!MatchesExistingMove(existingCommand, playerId, expectedPly, from, to, promotion))
            {
                throw new DomainException("game.command_conflict", "The command identifier cannot be reused for a different move.");
            }

            return;
        }

        if (expectedPly != ExpectedPly)
        {
            throw new DomainException("game.ply_conflict", "The game has advanced since the supplied snapshot.");
        }

        var expectedPlayerId = ExpectedPly % 2 == 0 ? WhitePlayerId : BlackPlayerId;
        if (playerId != expectedPlayerId)
        {
            throw new DomainException("game.wrong_turn", "It is not this player's turn.");
        }

        _moves.Add(GameMove.Create(Id, commandId, ExpectedPly + 1, playerId, from, to, promotion, san, fenAfter, pgnAfter, now));
        ExpectedPly++;
        CurrentFen = fenAfter;
        Pgn = pgnAfter;
        ClearDrawOffer();
        if (playerId == WhitePlayerId) WhiteTimeMs += incrementMs; else BlackTimeMs += incrementMs;
        ClockStartedAtUtc = now;
        Revision++;

        if (isGameOver)
        {
            if (string.IsNullOrWhiteSpace(result))
            {
                throw new DomainException("game.invalid_result", "A finished game requires a result.");
            }

            Status = GameStatus.Finished;
            Result = result;
            TerminationReason = string.IsNullOrWhiteSpace(terminationReason)
                ? result == "1/2-1/2" ? "Draw" : "RuleBased"
                : terminationReason;
            FinishedAtUtc = now;
        }
    }

    public bool ExpireClockIfNeeded(DateTimeOffset now)
    {
        if (Status != GameStatus.Active || IsClockPaused) return false;
        var elapsed = Math.Max(0, (long)(now - ClockStartedAtUtc).TotalMilliseconds);
        var whiteTurn = ExpectedPly % 2 == 0;
        if (whiteTurn) WhiteTimeMs = Math.Max(0, WhiteTimeMs - elapsed); else BlackTimeMs = Math.Max(0, BlackTimeMs - elapsed);
        ClockStartedAtUtc = now;
        if ((whiteTurn ? WhiteTimeMs : BlackTimeMs) > 0) return false;
        Status = GameStatus.Finished; Result = whiteTurn ? "0-1" : "1-0"; TerminationReason = "Timeout"; ClearDrawOffer(); FinishedAtUtc = now; Revision++; return true;
    }

    public void Resign(Guid playerId, DateTimeOffset now)
    {
        if (Status != GameStatus.Active)
        {
            throw new DomainException("game.not_active", "Only an active game can be resigned.");
        }
        if (IsClockPaused) throw new DomainException("game.clock_paused", "The game clock is paused by an administrator.");

        if (playerId != WhitePlayerId && playerId != BlackPlayerId)
        {
            throw new DomainException("game.not_participant", "Only game participants may resign.");
        }

        Status = GameStatus.Finished;
        Result = playerId == WhitePlayerId ? "0-1" : "1-0";
        TerminationReason = "Resignation";
        ClearDrawOffer();
        FinishedAtUtc = now;
        Revision++;
    }

    /// <summary>
    /// Cancels a newly-created game without assigning a competitive result. This is deliberately
    /// narrower than resignation: once either player has made a move, the durable game must be
    /// resolved through the normal game-result workflow.
    /// </summary>
    public void CancelBeforeFirstMove(DateTimeOffset now)
    {
        if (Status == GameStatus.Cancelled) return;
        if (Status != GameStatus.Active)
            throw new DomainException("game.cannot_cancel", "Only an active game can be cancelled.");
        if (IsClockPaused) throw new DomainException("game.clock_paused", "The game clock is paused by an administrator.");
        if (ExpectedPly != 0)
            throw new DomainException("game.cancel_after_move", "A game with recorded moves cannot be cancelled.");

        Status = GameStatus.Cancelled;
        TerminationReason = "Cancelled";
        ClearDrawOffer();
        FinishedAtUtc = now;
        Revision++;
    }

    /// <summary>Stops the authoritative clock without changing whose turn it is or the position.</summary>
    public void PauseClock(DateTimeOffset now)
    {
        if (Status != GameStatus.Active) throw new DomainException("game.not_active", "Only an active game can be paused.");
        if (IsClockPaused) return;
        ExpireClockIfNeeded(now);
        if (Status != GameStatus.Active) return;
        IsClockPaused = true;
        ClockPausedAtUtc = now;
        Revision++;
    }

    /// <summary>Resumes a previously paused clock from the current instant, excluding paused time.</summary>
    public void ResumeClock(DateTimeOffset now)
    {
        if (Status != GameStatus.Active) throw new DomainException("game.not_active", "Only an active game can be resumed.");
        if (!IsClockPaused) return;
        IsClockPaused = false;
        ClockPausedAtUtc = null;
        ClockStartedAtUtc = now;
        Revision++;
    }

    /// <summary>Records an operator's final chess result. The board and PGN remain immutable evidence.</summary>
    public void ResolveAdministratively(string result, DateTimeOffset now, string terminationReason = "AdministrativeResolution")
    {
        if (Status != GameStatus.Active) throw new DomainException("game.not_active", "Only an active game can be resolved.");
        if (result is not ("1-0" or "0-1" or "1/2-1/2")) throw new DomainException("game.invalid_result", "The administrative result is invalid.");
        Status = GameStatus.Finished;
        Result = result;
        TerminationReason = terminationReason;
        ClearDrawOffer();
        IsClockPaused = false;
        ClockPausedAtUtc = null;
        FinishedAtUtc = now;
        Revision++;
    }

    /// <summary>Cancels a non-tournament game with no competitive result, preserving its moves and audit record.</summary>
    public void CancelAdministratively(DateTimeOffset now)
    {
        if (Status == GameStatus.Cancelled) return;
        if (Status != GameStatus.Active) throw new DomainException("game.cannot_cancel", "Only an active game can be cancelled.");
        Status = GameStatus.Cancelled;
        TerminationReason = "AdministrativeCancellation";
        ClearDrawOffer();
        IsClockPaused = false;
        ClockPausedAtUtc = null;
        FinishedAtUtc = now;
        Revision++;
    }

    public void OfferDraw(Guid playerId, DateTimeOffset now)
    {
        EnsureActiveParticipant(playerId);
        if (ExpectedPly < 4)
            throw new DomainException("game.draw_offer_too_early", "A draw may be offered after each player has made two moves.");
        if (DrawOfferByPlayerId == playerId) return;
        if (DrawOfferByPlayerId is not null)
            throw new DomainException("game.draw_offer_pending", "The opponent already has a pending draw offer.");

        DrawOfferByPlayerId = playerId;
        DrawOfferCreatedAtUtc = now;
        Revision++;
    }

    public void AcceptDraw(Guid playerId, DateTimeOffset now)
    {
        EnsureActiveParticipant(playerId);
        if (DrawOfferByPlayerId is null)
            throw new DomainException("game.draw_offer_not_found", "There is no pending draw offer.");
        if (DrawOfferByPlayerId == playerId)
            throw new DomainException("game.draw_offer_owner", "The player who offered a draw cannot accept it.");

        Status = GameStatus.Finished;
        Result = "1/2-1/2";
        TerminationReason = "DrawAgreement";
        ClearDrawOffer();
        FinishedAtUtc = now;
        Revision++;
    }

    public void DeclineDraw(Guid playerId)
    {
        EnsureActiveParticipant(playerId);
        if (DrawOfferByPlayerId is null) return;
        if (DrawOfferByPlayerId == playerId)
            throw new DomainException("game.draw_offer_owner", "The player who offered a draw cannot decline it.");

        ClearDrawOffer();
        Revision++;
    }

    public void WithdrawDraw(Guid playerId)
    {
        EnsureActiveParticipant(playerId);
        if (DrawOfferByPlayerId is null) return;
        if (DrawOfferByPlayerId != playerId)
            throw new DomainException("game.draw_offer_not_owner", "Only the player who offered a draw can withdraw it.");

        ClearDrawOffer();
        Revision++;
    }

    private void EnsureActiveParticipant(Guid playerId)
    {
        if (Status != GameStatus.Active)
            throw new DomainException("game.not_active", "Only an active game can change its draw offer.");
        if (IsClockPaused)
            throw new DomainException("game.clock_paused", "The game clock is paused by an administrator.");
        if (playerId != WhitePlayerId && playerId != BlackPlayerId)
            throw new DomainException("game.not_participant", "Only game participants may change a draw offer.");
    }

    private void ClearDrawOffer()
    {
        DrawOfferByPlayerId = null;
        DrawOfferCreatedAtUtc = null;
    }

    private static bool MatchesExistingMove(GameMove existing, Guid playerId, int expectedPly, string from, string to, string? promotion) =>
        existing.PlayerId == playerId &&
        existing.Ply - 1 == expectedPly &&
        string.Equals(existing.From, from, StringComparison.Ordinal) &&
        string.Equals(existing.To, to, StringComparison.Ordinal) &&
        string.Equals(existing.Promotion, promotion, StringComparison.OrdinalIgnoreCase);
}
