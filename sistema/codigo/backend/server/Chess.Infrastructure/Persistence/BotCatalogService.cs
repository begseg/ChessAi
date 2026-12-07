using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Chess.Domain.Backoffice;
using Chess.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Chess.Infrastructure.Persistence;

internal sealed class BotCatalogService(ChessDbContext db) : IBotCatalogService
{
    public async Task<IReadOnlyCollection<ActiveBotDto>> ListActiveAsync(CancellationToken cancellationToken) =>
        await ActiveBots().ToArrayAsync(cancellationToken);

    public async Task<ActiveBotDto> GetActiveAsync(Guid botId, CancellationToken cancellationToken) =>
        await ActiveBots(botId).SingleOrDefaultAsync(cancellationToken)
        ?? throw new DomainException("bot.not_available", "The selected bot is not available for practice.");

    private IQueryable<ActiveBotDto> ActiveBots(Guid? botId = null) =>
        from bot in db.Bots.AsNoTracking()
        join category in db.BotCategories.AsNoTracking() on bot.CategoryId equals category.Id
        where bot.Status == PublicationStatus.Active
            && category.Status == PublicationStatus.Active
            && (!botId.HasValue || bot.Id == botId.Value)
        orderby category.SortOrder, bot.Difficulty, bot.Name
        select new ActiveBotDto(bot.Id, bot.Name, bot.Description, category.Id, category.Name, category.ImageUrl, bot.Difficulty, bot.Rating, bot.ImageUrl, bot.MinThinkTimeSeconds, bot.MaxThinkTimeSeconds, bot.EngineConfiguration);
}
