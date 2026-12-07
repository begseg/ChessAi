namespace Chess.Contracts.V1;

public sealed record StudyVariationDto(Guid Id, Guid? ParentVariationId, string Name, string Fen, string Pgn, string Orientation, int SortOrder);
public sealed record StudyChapterDto(Guid Id, string Name, string Fen, string Pgn, string Orientation, int SortOrder, IReadOnlyCollection<StudyVariationDto> Variations);
public sealed record StudyDto(Guid Id, string Title, string Description, string Visibility, string Status, DateTimeOffset CreatedAtUtc, IReadOnlyCollection<StudyChapterDto> Chapters);
public sealed record PublicStudySearchQueryDto(string? Search, int Page = 1, int PageSize = 12);
public sealed record PublicStudyPageDto(IReadOnlyCollection<StudyDto> Items, int Page, int PageSize, int TotalCount);
public sealed record SaveStudyRequest(string Title, string? Description, string Visibility, string Status);
public sealed record SaveStudyChapterRequest(string Name, string Fen, string Pgn, string Orientation, int SortOrder);
public sealed record SaveStudyVariationRequest(Guid? ParentVariationId, string Name, string Fen, string Pgn, string Orientation, int SortOrder);
public sealed record StudyGuestDto(Guid UserId, string DisplayName, string Role, bool IsActive, DateTimeOffset CreatedAtUtc, DateTimeOffset? RevokedAtUtc);
public sealed record SaveStudyGuestRequest(Guid UserId, string Role = "Editor");
public sealed record CreateStudyShareLinkRequest(int ExpiresInHours = 24);
public sealed record StudyShareLinkDto(Guid Id, DateTimeOffset ExpiresAtUtc, DateTimeOffset CreatedAtUtc, DateTimeOffset? RevokedAtUtc);
public sealed record CreatedStudyShareLinkDto(Guid Id, string Token, DateTimeOffset ExpiresAtUtc);
