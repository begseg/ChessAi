using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Identity;
using Chess.Domain.Training;
using Chess.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Chess.Api.IntegrationTests;

public sealed class BattleRushLegacyFallbackTests(PublicApiFactory factory) : IClassFixture<PublicApiFactory>
{
    [Fact]
    public async Task FriendChallengeUsesLegacyDefaultsAndAvailablePuzzleCountWithoutAdministrativeConfiguration()
    {
        _ = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var challenger = UserAccount.Create($"battle-fallback-challenger-{Guid.NewGuid():N}@local.test", "Fallback challenger", now);
        var opponent = UserAccount.Create($"battle-fallback-opponent-{Guid.NewGuid():N}@local.test", "Fallback opponent", now);
        var topic = PuzzleTopic.Create($"BATTLE-FALLBACK-{Guid.NewGuid():N}", "Fallback topic", null, 0, PublicationStatus.Active, now);
        var puzzles = Enumerable.Range(0, 2).Select(index => Puzzle.Create(
            topic.Id,
            $"BATTLE-FALLBACK-{index}-{Guid.NewGuid():N}",
            $"Fallback puzzle {index}",
            null,
            index,
            null,
            "1. e4",
            "e2e4",
            "e2e4",
            "e2e4",
            "Normal",
            null,
            PublicationStatus.Active,
            now)).ToArray();

        await using (var setup = factory.Services.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<ChessDbContext>();
            Assert.Empty(db.BattleRushConfigurations.Where(item => item.IsActive));
            db.Users.AddRange(challenger, opponent);
            db.UserFriends.Add(UserFriend.Create(challenger.Id, opponent.Id, now));
            db.PuzzleTopics.Add(topic);
            db.Puzzles.AddRange(puzzles);
            await db.SaveChangesAsync();
        }

        await using var scope = factory.Services.CreateAsyncScope();
        var battle = await scope.ServiceProvider.GetRequiredService<ITrainingService>().CreateBattleAsync(
            new CreateBattleRushRequest(opponent.Id, "Normal", "Friend"),
            challenger.Id,
            CancellationToken.None);

        Assert.Equal(5, battle.DurationMinutes);
        Assert.Equal(2, battle.TargetExercises);
        Assert.Equal(3, battle.MaximumErrors);
        Assert.Equal(2, battle.Puzzles.Count);
    }
}
