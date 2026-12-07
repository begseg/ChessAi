namespace Chess.Contracts.V1;

/// <summary>Safe public projection of a configured bot. Engine parameters stay server-side.</summary>
public sealed record ActiveBotDto(
    Guid Id,
    string Name,
    string? Description,
    Guid CategoryId,
    string CategoryName,
    string? CategoryImageUrl,
    int Difficulty,
    int Rating,
    string? ImageUrl,
    decimal MinThinkTimeSeconds = 0,
    decimal MaxThinkTimeSeconds = 0,
    string? EngineConfiguration = null);
