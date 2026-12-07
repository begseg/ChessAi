namespace Chess.Domain.Games;

public sealed class GameMove
{
    private GameMove()
    {
    }

    public Guid Id { get; private set; }

    public Guid GameId { get; private set; }

    public Guid CommandId { get; private set; }

    public int Ply { get; private set; }

    public Guid PlayerId { get; private set; }

    public string From { get; private set; } = string.Empty;

    public string To { get; private set; } = string.Empty;

    public string? Promotion { get; private set; }

    public string San { get; private set; } = string.Empty;

    public string FenAfter { get; private set; } = string.Empty;

    public string PgnAfter { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public static GameMove Create(
        Guid gameId,
        Guid commandId,
        int ply,
        Guid playerId,
        string from,
        string to,
        string? promotion,
        string san,
        string fenAfter,
        string pgnAfter,
        DateTimeOffset now) =>
        new()
        {
            Id = Guid.NewGuid(),
            GameId = gameId,
            CommandId = commandId,
            Ply = ply,
            PlayerId = playerId,
            From = from,
            To = to,
            Promotion = promotion,
            San = san,
            FenAfter = fenAfter,
            PgnAfter = pgnAfter,
            CreatedAtUtc = now
        };
}
