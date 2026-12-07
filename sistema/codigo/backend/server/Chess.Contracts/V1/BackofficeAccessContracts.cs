namespace Chess.Contracts.V1;

public sealed record BackofficeResourcePermissionDto(string Resource, IReadOnlyCollection<string> Actions);
public sealed record BackofficePermissionSnapshotDto(IReadOnlyCollection<BackofficeResourcePermissionDto> Resources);
