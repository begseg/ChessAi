using Chess.Domain.Common;

namespace Chess.Domain.Content;

public enum CatalogKind { BotCategory, Bot, PuzzleTopic, Puzzle, LessonCategory, Lesson, Study, StudyChapter }
public enum CatalogStatus { Active, Inactive }

public sealed class CatalogEntry
{
    private CatalogEntry() { }
    public Guid Id { get; private set; }
    public CatalogKind Kind { get; private set; }
    public Guid? ParentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public CatalogStatus Status { get; private set; }
    public string ConfigurationJson { get; private set; } = "{}";
    public DateTimeOffset CreatedAtUtc { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public static CatalogEntry Create(CatalogKind kind, Guid? parentId, string code, string name, string? description, int sortOrder, string? configurationJson, DateTimeOffset now) =>
        new() { Id = Guid.NewGuid(), Kind = kind, ParentId = parentId, Code = Required(code, "content.code_required", 80), Name = Required(name, "content.name_required", 160), Description = (description ?? string.Empty).Trim(), SortOrder = sortOrder, Status = CatalogStatus.Active, ConfigurationJson = Json(configurationJson), CreatedAtUtc = now, UpdatedAtUtc = now };

    public void Update(Guid? parentId, string code, string name, string? description, int sortOrder, CatalogStatus status, string? configurationJson, DateTimeOffset now)
    { ParentId = parentId; Code = Required(code, "content.code_required", 80); Name = Required(name, "content.name_required", 160); Description = (description ?? string.Empty).Trim(); SortOrder = sortOrder; Status = status; ConfigurationJson = Json(configurationJson); UpdatedAtUtc = now; }

    private static string Required(string value, string code, int maxLength)
    { var normalized = value?.Trim() ?? string.Empty; if (normalized.Length < 2 || normalized.Length > maxLength) throw new DomainException(code, "A value with a valid length is required."); return normalized; }
    private static string Json(string? value)
    { var normalized = string.IsNullOrWhiteSpace(value) ? "{}" : value.Trim(); try { _ = System.Text.Json.JsonDocument.Parse(normalized); } catch { throw new DomainException("content.invalid_configuration", "Configuration must be valid JSON."); } return normalized; }
}
