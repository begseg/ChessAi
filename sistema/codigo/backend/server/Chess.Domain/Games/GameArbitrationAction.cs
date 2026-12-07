using Chess.Domain.Common;

namespace Chess.Domain.Games;

/// <summary>Immutable, operator-attributed trail for exceptional game administration.</summary>
public sealed class GameArbitrationAction
{
    private GameArbitrationAction() { }

    public Guid Id { get; private set; }
    public Guid GameId { get; private set; }
    public Guid AdministratorUserId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string Reason { get; private set; } = string.Empty;
    public string? Result { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static GameArbitrationAction Create(Guid gameId, Guid administratorUserId, string action, string reason, string? result, DateTimeOffset now)
    {
        var normalizedAction = (action ?? string.Empty).Trim();
        var normalizedReason = (reason ?? string.Empty).Trim();
        if (gameId == Guid.Empty || administratorUserId == Guid.Empty || normalizedAction.Length is < 3 or > 40 || normalizedReason.Length is < 3 or > 500)
            throw new DomainException("game.invalid_arbitration_action", "An administrator, action and reason between 3 and 500 characters are required.");
        return new GameArbitrationAction { Id = Guid.NewGuid(), GameId = gameId, AdministratorUserId = administratorUserId, Action = normalizedAction, Reason = normalizedReason, Result = result, CreatedAtUtc = now };
    }
}
