using Microsoft.AspNetCore.Http;

namespace Chess.Api.Infrastructure;

/// <summary>Private local storage for classroom chat attachments. Files never live under wwwroot.</summary>
public sealed class ClassroomChatAttachmentStorage(IWebHostEnvironment environment)
{
    private const long MaximumBytes = 5 * 1024 * 1024;
    private string Root => Path.Combine(environment.ContentRootPath, "App_Data", "classroom-chat-attachments");

    public async Task<ManagedClassroomChatAttachment> SaveAsync(Guid sessionId, Guid actorId, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw new BadHttpRequestException("A chat attachment is required.");
        if (file.Length > MaximumBytes || file.Length > int.MaxValue) throw new BadHttpRequestException("Chat attachments must be at most 5 MB.");
        await using var source = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await source.CopyToAsync(buffer, ct);
        var (extension, contentType) = Classify(file.ContentType, buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        var key = $"{sessionId:N}/{actorId:N}/{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, buffer.ToArray(), ct);
        return new ManagedClassroomChatAttachment(key, Path.GetFileName(file.FileName), contentType);
    }

    public bool ExistsForSender(Guid sessionId, Guid actorId, string? key) => key is not null && System.Text.RegularExpressions.Regex.IsMatch(key, $"^{sessionId:N}/{actorId:N}/[a-f0-9]{{32}}\\.(pdf|png|jpg|webp)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant) && File.Exists(Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar)));
    public bool ExistsForSession(Guid sessionId, string? key) => key is not null && System.Text.RegularExpressions.Regex.IsMatch(key, $"^{sessionId:N}/[a-f0-9]{{32}}/[a-f0-9]{{32}}\\.(pdf|png|jpg|webp)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant) && File.Exists(Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar)));
    public bool MatchesForSender(Guid sessionId, Guid actorId, string? key, string? fileName, string? contentType)
    {
        if (!ExistsForSender(sessionId, actorId, key) || string.IsNullOrWhiteSpace(fileName) || string.IsNullOrWhiteSpace(contentType)) return false;
        var safeFileName = Path.GetFileName(fileName);
        var extension = Path.GetExtension(key!);
        return string.Equals(fileName, safeFileName, StringComparison.Ordinal)
            && string.Equals(Path.GetExtension(safeFileName), extension, StringComparison.OrdinalIgnoreCase)
            && string.Equals(contentType, ContentTypeForExtension(extension), StringComparison.OrdinalIgnoreCase);
    }
    public (Stream Stream, string ContentType, string FileName) Open(Guid sessionId, string key, string fileName)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(key, $"^{sessionId:N}/[a-f0-9]{{32}}/[a-f0-9]{{32}}\\.(pdf|png|jpg|webp)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant))
            throw new FileNotFoundException("Classroom chat attachment was not found.");
        var path = Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) throw new FileNotFoundException("Classroom chat attachment was not found.");
        var safeFileName = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(safeFileName) || !string.Equals(Path.GetExtension(safeFileName), Path.GetExtension(path), StringComparison.OrdinalIgnoreCase)) throw new FileNotFoundException("Classroom chat attachment was not found.");
        return (File.OpenRead(path), ContentTypeForExtension(Path.GetExtension(path)), safeFileName);
    }

    private static string ContentTypeForExtension(string extension) => extension.ToLowerInvariant() switch
    {
        ".pdf" => "application/pdf",
        ".png" => "image/png",
        ".jpg" => "image/jpeg",
        ".webp" => "image/webp",
        _ => throw new FileNotFoundException("Classroom chat attachment was not found.")
    };

    private static (string Extension, string ContentType) Classify(string? declared, ReadOnlySpan<byte> content)
    {
        var result = content switch
        {
            _ when content.Length >= 8 && content[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) => (".png", "image/png"),
            _ when content.Length >= 3 && content[0] == 255 && content[1] == 216 && content[2] == 255 => (".jpg", "image/jpeg"),
            _ when content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content.Slice(8, 4).SequenceEqual("WEBP"u8) => (".webp", "image/webp"),
            _ when content.Length >= 5 && content[..5].SequenceEqual("%PDF-"u8) => (".pdf", "application/pdf"),
            _ => throw new BadHttpRequestException("Only valid PDF, PNG, JPEG and WebP classroom attachments are allowed.")
        };
        if (!string.Equals(declared, result.Item2, StringComparison.OrdinalIgnoreCase)) throw new BadHttpRequestException("The chat attachment content does not match its declared type.");
        return result;
    }
}

public sealed record ManagedClassroomChatAttachment(string Key, string FileName, string ContentType);
