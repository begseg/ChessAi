using Chess.Domain.Common;

namespace Chess.Domain.Competition;

public sealed class TournamentChatMessage
{
    private TournamentChatMessage() { }

    public Guid Id { get; private set; }
    public Guid TournamentId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public Guid CommandId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public DateTimeOffset SentAtUtc { get; private set; }
    public bool IsDeleted { get; private set; }
    public Guid? DeletedByUserId { get; private set; }
    public DateTimeOffset? DeletedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static TournamentChatMessage Create(Guid tournamentId, Guid authorUserId, Guid commandId, string text, DateTimeOffset now)
    {
        if (tournamentId == Guid.Empty || authorUserId == Guid.Empty || commandId == Guid.Empty)
            throw new DomainException("tournament_chat.identity_required", "Tournament, author and command are required.");
        var normalized = Normalize(text);
        return new TournamentChatMessage
        {
            Id = Guid.NewGuid(),
            TournamentId = tournamentId,
            AuthorUserId = authorUserId,
            CommandId = commandId,
            Text = normalized,
            SentAtUtc = now
        };
    }

    public void Delete(Guid actorUserId, DateTimeOffset now)
    {
        if (actorUserId == Guid.Empty) throw new DomainException("tournament_chat.actor_required", "A moderator is required.");
        if (IsDeleted) return;
        IsDeleted = true;
        DeletedByUserId = actorUserId;
        DeletedAtUtc = now;
    }

    private static string Normalize(string? text)
    {
        var normalized = (text ?? string.Empty).Trim();
        if (normalized.Length is < 1 or > 500)
            throw new DomainException("tournament_chat.invalid_message", "A tournament chat message must contain from 1 through 500 characters.");
        if (normalized.Any(character => char.IsControl(character) && character is not '\n' and not '\r' and not '\t'))
            throw new DomainException("tournament_chat.invalid_message", "The tournament chat message contains unsupported control characters.");
        return normalized;
    }
}
