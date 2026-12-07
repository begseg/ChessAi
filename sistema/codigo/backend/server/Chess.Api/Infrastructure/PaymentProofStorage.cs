using Microsoft.AspNetCore.Http;

namespace Chess.Api.Infrastructure;

/// <summary>Private local storage for payment evidence; files are deliberately outside wwwroot.</summary>
public sealed class PaymentProofStorage(IWebHostEnvironment environment)
{
    private const long MaximumBytes = 5 * 1024 * 1024;
    private string Root => Path.Combine(environment.ContentRootPath, "App_Data", "payment-proofs");

    public async Task<ManagedPaymentProof> SaveAsync(Guid studentId, Guid enrollmentId, IFormFile? file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) throw new BadHttpRequestException("A payment proof file is required.");
        if (file.Length > MaximumBytes) throw new BadHttpRequestException("Payment proof exceeds the 5 MB limit.");
        if (file.Length > int.MaxValue) throw new BadHttpRequestException("Payment proof is too large.");
        await using var source = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await source.CopyToAsync(buffer, ct);
        var content = buffer.ToArray();
        var (extension, contentType) = Classify(file.ContentType, content);
        var key = $"{studentId:N}/{enrollmentId:N}/{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        var temporary = fullPath + ".uploading";
        await File.WriteAllBytesAsync(temporary, content, ct);
        File.Move(temporary, fullPath);
        return new ManagedPaymentProof(key, file.FileName, contentType);
    }

    public bool Exists(Guid studentId, Guid enrollmentId, string? key) =>
        IsOwnedKey(studentId, enrollmentId, key) && File.Exists(Path.Combine(Root, key!.Replace('/', Path.DirectorySeparatorChar)));

    public (Stream Stream, string ContentType, string FileName) Open(string key)
    {
        var path = Path.Combine(Root, key.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(path)) throw new FileNotFoundException("Payment proof was not found.");
        var extension = Path.GetExtension(path).ToLowerInvariant();
        return (File.OpenRead(path), extension == ".pdf" ? "application/pdf" : extension == ".png" ? "image/png" : "image/jpeg", $"comprobante{extension}");
    }

    private static bool IsOwnedKey(Guid studentId, Guid enrollmentId, string? key) => key is not null && System.Text.RegularExpressions.Regex.IsMatch(key, $"^{studentId:N}/{enrollmentId:N}/[a-f0-9]{{32}}\\.(pdf|png|jpg)$", System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    private static (string Extension, string ContentType) Classify(string? declared, ReadOnlySpan<byte> content)
    {
        var result = content switch
        {
            _ when content.Length >= 8 && content[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) => (".png", "image/png"),
            _ when content.Length >= 3 && content[0] == 255 && content[1] == 216 && content[2] == 255 => (".jpg", "image/jpeg"),
            _ when content.Length >= 5 && content[..5].SequenceEqual("%PDF-"u8) => (".pdf", "application/pdf"),
            _ => throw new BadHttpRequestException("Only valid PDF, PNG and JPEG payment proofs are allowed.")
        };
        if (!string.Equals(declared, result.Item2, StringComparison.OrdinalIgnoreCase)) throw new BadHttpRequestException("Payment proof content does not match its declared type.");
        return result;
    }
}

public sealed record ManagedPaymentProof(string Key, string FileName, string ContentType);
