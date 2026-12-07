namespace Chess.Contracts.V1;

public sealed record AnnouncementDto(Guid Id, string Title, string ShortDescription, string Description, string? ImagePath, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, string Status);
public sealed record BroadcastDto(Guid Id, string Title, string Description, string LinkUrl, string? ImagePath, DateTimeOffset StartsAtUtc, DateTimeOffset? EndsAtUtc, string Status);
public sealed record SaveAnnouncementRequest(string Title, string ShortDescription, string Description, DateTimeOffset StartsAtUtc, DateTimeOffset EndsAtUtc, string Status);
public sealed record SaveBroadcastRequest(string Title, string? Description, string LinkUrl, DateTimeOffset StartsAtUtc, DateTimeOffset? EndsAtUtc, string Status);
