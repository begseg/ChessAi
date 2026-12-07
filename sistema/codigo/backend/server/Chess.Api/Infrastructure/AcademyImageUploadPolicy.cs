using Microsoft.AspNetCore.Http;

namespace Chess.Api.Infrastructure;

public sealed record ValidatedImageUpload(byte[] Content, string Extension);

public static class AcademyImageUploadPolicy
{
    public static async Task<ValidatedImageUpload?> ReadAsync(IFormFile? file, long maximumBytes, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return null;
        if (file.Length > maximumBytes)
        {
            var maximumMegabytes = maximumBytes / (1024 * 1024);
            throw new BadHttpRequestException($"Image exceeds the {maximumMegabytes} MB limit.");
        }
        if (file.Length > int.MaxValue) throw new BadHttpRequestException("Image is too large.");

        await using var source = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await source.CopyToAsync(buffer, cancellationToken);
        var content = buffer.ToArray();
        if (content.Length != file.Length) throw new BadHttpRequestException("Image upload was incomplete.");
        return new ValidatedImageUpload(content, ExtensionFor(file.ContentType, content));
    }

    public static string ExtensionFor(string? contentType, ReadOnlySpan<byte> content)
    {
        var actual = content switch
        {
            _ when IsPng(content) => (Mime: "image/png", Extension: ".png"),
            _ when IsJpeg(content) => (Mime: "image/jpeg", Extension: ".jpg"),
            _ when IsWebp(content) => (Mime: "image/webp", Extension: ".webp"),
            _ => throw new BadHttpRequestException("Only valid PNG, JPEG and WebP images are allowed.")
        };

        if (!string.Equals(contentType, actual.Mime, StringComparison.OrdinalIgnoreCase))
            throw new BadHttpRequestException("The image content does not match its declared type.");
        return actual.Extension;
    }

    private static bool IsPng(ReadOnlySpan<byte> content) => content.Length >= 8 && content[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
    private static bool IsJpeg(ReadOnlySpan<byte> content) => content.Length >= 3 && content[0] == 255 && content[1] == 216 && content[2] == 255;
    private static bool IsWebp(ReadOnlySpan<byte> content) => content.Length >= 12 && content[..4].SequenceEqual("RIFF"u8) && content.Slice(8, 4).SequenceEqual("WEBP"u8);
}
