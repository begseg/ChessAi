namespace Chess.Contracts.V1;
public sealed record ContentCatalogItemDto(Guid Id, string Kind, Guid? ParentId, string Code, string Name, string Description, int SortOrder, string Status, string ConfigurationJson, DateTimeOffset UpdatedAtUtc);
public sealed record SaveContentCatalogItemRequest(string Kind, Guid? ParentId, string Code, string Name, string? Description, int SortOrder, string Status, string? ConfigurationJson);
