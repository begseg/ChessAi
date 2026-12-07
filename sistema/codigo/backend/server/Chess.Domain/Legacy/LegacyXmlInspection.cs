using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

public sealed record LegacyXmlInspectionResult(string Kind, string? Identifier, int ElementCount, int CDataCount, string Sha256, bool IsQuarantined, IReadOnlyCollection<string> QuarantineReasons);

public static class LegacyXmlInspection
{
    private const int MaximumCharacters = 1_000_000;
    private const int MaximumElements = 50_000;
    private const int MaximumDepth = 64;
    private static readonly HashSet<string> SupportedRoots = ["Table", "Workflow", "Environment", "Template"];
    private static readonly string[] ExecutableMarkers = ["Expression", "SXP", "ExecutionSP", "ValidationSP", "ProcessValue", "Activity", "Script"];
    private static readonly string[] SensitiveMarkers = ["password", "connectionstring", "secret", "token", "apikey", "api_key", "clientsecret", "privatekey"];

    public static LegacyXmlInspectionResult Inspect(string? xml)
    {
        if (string.IsNullOrWhiteSpace(xml) || xml.Length > MaximumCharacters)
            throw new DomainException("legacy_xml.invalid_size", "XML content is required and must not exceed one million characters.");
        try
        {
            using var reader = CreateSafeReader(xml);
            var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
            var root = document.Root ?? throw new DomainException("legacy_xml.empty", "XML must contain a root element.");
            if (!SupportedRoots.Contains(root.Name.LocalName)) throw new DomainException("legacy_xml.unsupported_root", "Only Table, Workflow, Environment and Template XML can be inspected.");
            var elements = root.DescendantsAndSelf().ToArray();
            if (elements.Length > MaximumElements || elements.Max(item => item.Ancestors().Count()) > MaximumDepth)
                throw new DomainException("legacy_xml.too_complex", "XML exceeds the allowed structural complexity for safe staging.");
            var reasons = elements.Where(element => IsExecutableMarker(element.Name.LocalName) || element.Attributes().Any(attribute => IsExecutableMarker(attribute.Name.LocalName))).Select(element => $"{element.Name.LocalName} requires manual review.")
                .Concat(elements.Where(element => IsSensitiveMarker(element.Name.LocalName) || element.Attributes().Any(attribute => IsSensitiveMarker(attribute.Name.LocalName))).Select(_ => "Sensitive configuration requires manual review."))
                .Concat(document.DescendantNodes().OfType<XCData>().Any() ? ["CDATA requires manual review."] : [])
                .Concat(root.Name.LocalName is "Table" or "Workflow" && string.IsNullOrWhiteSpace(root.Attribute("Id")?.Value ?? root.Element("Id")?.Value) ? [$"{root.Name.LocalName} has no identifier and requires manual review."] : [])
                .Distinct().OrderBy(value => value, StringComparer.Ordinal).ToArray();
            var identifier = root.Attribute("Id")?.Value ?? root.Element("Id")?.Value;
            var cdata = document.DescendantNodes().OfType<XCData>().Count();
            return new LegacyXmlInspectionResult(root.Name.LocalName, identifier, elements.Length, cdata, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(xml))), reasons.Length > 0, reasons);
        }
        catch (XmlException exception)
        {
            throw new DomainException("legacy_xml.invalid", $"XML could not be inspected safely: {exception.Message}");
        }
    }

    public static string RedactSecrets(string xml)
    {
        using var reader = CreateSafeReader(xml);
        var document = XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        var root = document.Root ?? throw new DomainException("legacy_xml.empty", "XML must contain a root element.");
        foreach (var element in root.DescendantsAndSelf().Where(item => IsSensitiveMarker(item.Name.LocalName))) { element.Value = "[REDACTED]"; foreach (var attribute in element.Attributes()) attribute.Value = "[REDACTED]"; }
        foreach (var attribute in root.DescendantsAndSelf().Attributes().Where(item => IsSensitiveMarker(item.Name.LocalName))) attribute.Value = "[REDACTED]";
        return document.ToString(SaveOptions.DisableFormatting);
    }

    private static XmlReader CreateSafeReader(string xml) => XmlReader.Create(new StringReader(xml), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaximumCharacters, MaxCharactersFromEntities = 0 });
    private static bool IsExecutableMarker(string name) => ExecutableMarkers.Any(marker => name.Contains(marker, StringComparison.OrdinalIgnoreCase));
    private static bool IsSensitiveMarker(string name) => SensitiveMarkers.Any(marker => name.Contains(marker, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Computes the durable fingerprint for the redacted XML that is actually
    /// parsed for contract review. UTF-16LE matches SQL Server's nvarchar
    /// representation, allowing the EF migration to backfill existing records
    /// without reading or changing legacy sources.
    /// </summary>
    public static string SanitizedContentSha256(string sanitizedXml) =>
        Convert.ToHexString(SHA256.HashData(Encoding.Unicode.GetBytes(sanitizedXml)));
}
