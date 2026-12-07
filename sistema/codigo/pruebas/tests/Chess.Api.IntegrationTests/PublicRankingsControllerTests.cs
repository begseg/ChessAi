using Chess.Api.Controllers;
using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Games;

namespace Chess.Api.IntegrationTests;

public sealed class PublicRankingsControllerTests
{
    [Fact]
    public async Task Standard_ReturnsThePublicLeaderboardContract()
    {
        var expected = new[] { new LeaderboardEntryDto(1, Guid.NewGuid(), "Jugador uno", 1216, 1, DateTimeOffset.UtcNow) };
        var controller = new PublicRankingsController(new StubRatingService(expected));

        var result = await controller.Standard(CancellationToken.None);

        Assert.Same(expected, result);
    }

    [Fact]
    public async Task StandardPage_NormalizesPaginationAndReturnsOnlyPublicEntries()
    {
        var now = DateTimeOffset.UtcNow;
        var expected = Enumerable.Range(1, 3)
            .Select(rank => new LeaderboardEntryDto(rank, Guid.NewGuid(), $"Jugador {rank}", 1200 + rank, rank, now))
            .ToArray();
        var controller = new PublicRankingsController(new StubRatingService(expected));

        var result = await controller.StandardPage(page: 99, pageSize: 500, cancellationToken: CancellationToken.None);

        Assert.Equal(1, result.Page);
        Assert.Equal(50, result.PageSize);
        Assert.Equal(3, result.TotalCount);
        Assert.Equal(1, result.TotalPages);
        Assert.Equal(expected, result.Items);
    }

    private sealed class StubRatingService(IReadOnlyCollection<LeaderboardEntryDto> entries) : IRatingService
    {
        public Task ApplyCompletedGameAsync(Game game, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyDictionary<Guid, GameRatingChangeDto>> GetGameRatingChangesAsync(Guid gameId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyDictionary<Guid, GameRatingChangeDto>>(new Dictionary<Guid, GameRatingChangeDto>());
        public Task<IReadOnlyCollection<LeaderboardEntryDto>> ListStandardLeaderboardAsync(CancellationToken cancellationToken) => Task.FromResult(entries);
        public Task<PersonalRatingDto> GetPersonalStandardRatingAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(new PersonalRatingDto(1200, 0, null));
        public Task<IReadOnlyCollection<PersonalRatingChangeDto>> ListPersonalStandardHistoryAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyCollection<PersonalRatingChangeDto>>([]);
    }
}
