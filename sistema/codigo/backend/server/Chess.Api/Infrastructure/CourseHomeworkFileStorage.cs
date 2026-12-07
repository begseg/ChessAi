using System.IO.Compression;
using Microsoft.AspNetCore.Http;

namespace Chess.Api.Infrastructure;

/// <summary>Private managed storage for legacy-style course material and homework deliveries.</summary>
public sealed class CourseHomeworkFileStorage(IWebHostEnvironment environment)
{
    private const long MaximumBytes = 10 * 1024 * 1024;
    private string Root => Path.Combine(environment.ContentRootPath, "App_Data", "course-homework");

    public Task<ManagedCourseHomeworkFile> SaveMaterialAsync(Guid sheetId, IFormFile? file, CancellationToken ct) =>
        SaveAsync($"materials/{sheetId:N}", file, ct);

    public Task<ManagedCourseHomeworkFile> SaveSubmissionAsync(Guid enrollmentId, Guid sheetId, IFormFile? file, CancellationToken ct) =>
        SaveAsync($"submissions/{enrollmentId:N}/{sheetId:N}", file, ct);

    public bool MatchesMaterial(Guid sheetId, string? key) => MatchesPrefix($"materials/{sheetId:N}/", key);
    public bool MatchesSubmission(Guid enrollmentId, Guid sheetId, string? key) => MatchesPrefix($"submissions/{enrollmentId:N}/{sheetId:N}/", key);

    public (Stream Stream, string ContentType, string FileName) Open(string key, string fileName, string contentType)
    {
        if (!ValidKey(key)) throw new FileNotFoundException("Course file was not found.");
        var path = Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) throw new FileNotFoundException("Course file was not found.");
        var safeName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeName) || safeName.Length > 180 || !AllowedContentTypes.Contains(contentType)) throw new FileNotFoundException("Course file was not found.");
        return (File.OpenRead(path), contentType, safeName);
    }

    public void Delete(string key)
    {
        if (!ValidKey(key)) return;
        var path = Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(path)) File.Delete(path);
    }

    private async Task<ManagedCourseHomeworkFile> SaveAsync(string prefix, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw new BadHttpRequestException("A homework file is required.");
        if (file.Length > MaximumBytes || file.Length > int.MaxValue) throw new BadHttpRequestException("Homework files must be at most 10 MB.");
        await using var source = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await source.CopyToAsync(buffer, ct);
        var content = buffer.ToArray();
        var (extension, contentType) = Classify(file.FileName, file.ContentType, content);
        var safeName = Path.GetFileName(file.FileName);
        if (string.IsNullOrWhiteSpace(safeName) || safeName.Length > 180) throw new BadHttpRequestException("The homework file name is invalid.");
        var key = $"{prefix}/{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".uploading";
        await File.WriteAllBytesAsync(temporary, content, ct);
        File.Move(temporary, path);
        return new ManagedCourseHomeworkFile(key, safeName, contentType, content.LongLength);
    }

    private bool MatchesPrefix(string prefix, string? key) => key is not null && key.StartsWith(prefix, StringComparison.Ordinal) && ValidKey(key) && File.Exists(Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar)));
    private static bool ValidKey(string key) => System.Text.RegularExpressions.Regex.IsMatch(key, "^(materials/[a-f0-9]{32}|submissions/[a-f0-9]{32}/[a-f0-9]{32})/[a-f0-9]{32}\\.(pdf|png|jpg|webp|docx|txt|pgn)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/pdf", "image/png", "image/jpeg", "image/webp",
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "text/plain", "application/x-chess-pgn"
    };

    private static (string Extension, string ContentType) Classify(string fileName, string? declared, byte[] content)
    {
        (string Extension, string ContentType) result = content switch
        {
            _ when content.Length >= 8 && content.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) => (".png", "image/png"),
            _ when content.Length >= 3 && content[0] == 255 && content[1] == 216 && content[2] == 255 => (".jpg", "image/jpeg"),
            _ when content.Length >= 12 && content.AsSpan(0, 4).SequenceEqual("RIFF"u8) && content.AsSpan(8, 4).SequenceEqual("WEBP"u8) => (".webp", "image/webp"),
            _ when content.Length >= 5 && content.AsSpan(0, 5).SequenceEqual("%PDF-"u8) => (".pdf", "application/pdf"),
            _ when IsDocx(content) => (".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"),
            _ when IsText(content) && string.Equals(Path.GetExtension(fileName), ".pgn", StringComparison.OrdinalIgnoreCase) => (".pgn", "application/x-chess-pgn"),
            _ when IsText(content) => (".txt", "text/plain"),
            _ => throw new BadHttpRequestException("Only valid PDF, DOCX, TXT, PGN, PNG, JPEG and WebP homework files are allowed.")
        };
        var declaredMatches = string.Equals(declared, result.ContentType, StringComparison.OrdinalIgnoreCase)
            || result.Extension == ".pgn" && string.Equals(declared, "text/plain", StringComparison.OrdinalIgnoreCase);
        if (!declaredMatches) throw new BadHttpRequestException("The homework file content does not match its declared type.");
        return result;
    }

    private static bool IsText(byte[] content) => content.Length > 0 && !content.Contains((byte)0);
    private static bool IsDocx(byte[] content)
    {
        if (content.Length < 4 || content[0] != (byte)'P' || content[1] != (byte)'K') return false;
        try
        {
            using var stream = new MemoryStream(content, writable: false);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: false);
            return archive.GetEntry("[Content_Types].xml") is not null && archive.GetEntry("word/document.xml") is not null;
        }
        catch (InvalidDataException) { return false; }
    }
}

public sealed record ManagedCourseHomeworkFile(string Key, string FileName, string ContentType, long Size);
