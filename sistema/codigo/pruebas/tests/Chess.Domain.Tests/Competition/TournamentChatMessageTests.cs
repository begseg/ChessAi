using Chess.Domain.Common;
using Chess.Domain.Competition;

namespace Chess.Domain.Tests.Competition;

public sealed class TournamentChatMessageTests
{
    [Fact]
    public void Create_NormalizesPlainText_AndDeleteProducesDurableTombstone()
    {
        var now = DateTimeOffset.UtcNow;
        var item = TournamentChatMessage.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "  Buena partida ♟️  ", now);
        Assert.Equal("Buena partida ♟️", item.Text);
        Assert.False(item.IsDeleted);
        var moderator = Guid.NewGuid();
        item.Delete(moderator, now.AddMinutes(1));
        item.Delete(moderator, now.AddMinutes(2));
        Assert.True(item.IsDeleted);
        Assert.Equal(moderator, item.DeletedByUserId);
        Assert.Equal(now.AddMinutes(1), item.DeletedAtUtc);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsEmptyText(string text)
    {
        var error = Assert.Throws<DomainException>(() => TournamentChatMessage.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), text, DateTimeOffset.UtcNow));
        Assert.Equal("tournament_chat.invalid_message", error.Code);
    }
}
