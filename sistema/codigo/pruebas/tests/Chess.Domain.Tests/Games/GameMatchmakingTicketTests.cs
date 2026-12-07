using Chess.Domain.Common;
using Chess.Domain.Games;

namespace Chess.Domain.Tests.Games;

public sealed class GameMatchmakingTicketTests
{
    [Fact]
    public void Match_AssignsExactlyOneGameWhileQueued()
    {
        var now = DateTimeOffset.UtcNow;
        var ticket = GameMatchmakingTicket.Create(Guid.NewGuid(), "5+3", now, now.AddMinutes(5));
        var gameId = Guid.NewGuid();

        ticket.Match(gameId, now);

        Assert.Equal(GameMatchmakingTicketStatus.Matched, ticket.Status);
        Assert.Equal(gameId, ticket.GameId);
        Assert.Throws<DomainException>(() => ticket.Match(Guid.NewGuid(), now));
    }

    [Fact]
    public void Cancel_OnlyAllowsTheQueuedPlayerAndExpiresBeforeCancelling()
    {
        var userId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var ticket = GameMatchmakingTicket.Create(userId, "10+0", now, now.AddMinutes(5));

        Assert.Throws<DomainException>(() => ticket.Cancel(Guid.NewGuid(), now));
        ticket.Cancel(userId, now);
        Assert.Equal(GameMatchmakingTicketStatus.Cancelled, ticket.Status);
        ticket.Cancel(userId, now.AddSeconds(1));
        Assert.Equal(GameMatchmakingTicketStatus.Cancelled, ticket.Status);

        var expired = GameMatchmakingTicket.Create(userId, "10+0", now, now.AddMinutes(1));
        Assert.Throws<DomainException>(() => expired.Cancel(userId, now.AddMinutes(2)));
        Assert.Equal(GameMatchmakingTicketStatus.Expired, expired.Status);
    }
}
