using Chess.Application.Abstractions;
using Chess.Contracts.V1;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Chess.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/v1/public/rankings")]
public sealed class PublicRankingsController(IRatingService ratings) : ControllerBase
{
    [HttpGet("standard")]
    [ProducesResponseType<IReadOnlyCollection<LeaderboardEntryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyCollection<LeaderboardEntryDto>> Standard(CancellationToken cancellationToken) =>
        ratings.ListStandardLeaderboardAsync(cancellationToken);

    [HttpGet("standard/by-type/{typeCode}")]
    [ProducesResponseType<IReadOnlyCollection<LeaderboardEntryDto>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyCollection<LeaderboardEntryDto>> ByType(string typeCode, CancellationToken cancellationToken) =>
        ratings.ListRatingLeaderboardAsync(typeCode, cancellationToken);

    [HttpGet("standard-page")]
    [ProducesResponseType<LeaderboardPageDto>(StatusCodes.Status200OK)]
    public async Task<LeaderboardPageDto> StandardPage([FromQuery] int page = 1, [FromQuery] int pageSize = 25, [FromQuery] string typeCode = "1", [FromQuery] string? search = null, CancellationToken cancellationToken = default)
    {
        var entries = typeCode == "1"
            ? await ratings.ListStandardLeaderboardAsync(cancellationToken)
            : await ratings.ListRatingLeaderboardAsync(typeCode, cancellationToken);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var needle = search.Trim();
            entries = entries.Where(item => item.DisplayName.Contains(needle, StringComparison.OrdinalIgnoreCase)).ToArray();
        }
        var normalizedSize = Math.Clamp(pageSize, 1, 50);
        var totalPages = Math.Max(1, (int)Math.Ceiling(entries.Count / (double)normalizedSize));
        var normalizedPage = Math.Min(Math.Max(page, 1), totalPages);
        return new LeaderboardPageDto(entries.Skip((normalizedPage - 1) * normalizedSize).Take(normalizedSize).ToArray(), normalizedPage, normalizedSize, entries.Count, totalPages);
    }
}
