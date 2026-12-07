using Chess.Domain.Common;

namespace Chess.Domain.Games;

/// <summary>
/// Durable reservation for every active game, including direct, challenge and tournament
/// games. Its unique user index makes an active-game acquisition atomic across processes.
/// </summary>
public sealed class ActiveGameParticipant
{
    private ActiveGameParticipant() { }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid GameId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static ActiveGameParticipant Create(Guid gameId, Guid userId, DateTimeOffset now)
    {
        if (gameId == Guid.Empty || userId == Guid.Empty)
            throw new DomainException("game.invalid_active_participant", "An active-game participant requires a game and user.");
        return new ActiveGameParticipant { GameId = gameId, UserId = userId, CreatedAtUtc = now };
    }

    /// <summary>
    /// Carries the unique player reservation into the next game of the same tournament.
    /// The application service verifies that the previous game belongs to that tournament.
    /// </summary>
    public void ReassignToGame(Guid gameId, DateTimeOffset now)
    {
        if (gameId == Guid.Empty)
            throw new DomainException("game.invalid_active_participant", "An active-game reservation requires a game.");
        GameId = gameId;
        CreatedAtUtc = now;
    }
}
