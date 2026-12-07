using System.Xml;
using System.Xml.Linq;
using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

public sealed record LegacyXmlTableColumn(string SourceId, string Name, string DataType, bool Required, string? ReferencedTableId, string Implementation, string? ProposedTargetField, bool RequiresManualReview);
public sealed record LegacyXmlTableContract(string TableId, string SingularName, string PluralName, string? PhysicalName, string? ProposedTarget, bool AutomaticImportAllowed, IReadOnlyCollection<LegacyXmlTableColumn> Columns);

public static class LegacyXmlTableContractParser
{
    private const int MaximumCharacters = 1_000_000;
    // This is an anti-corruption catalog, not an importer.  It records the only
    // legacy identifiers which may be translated into new-domain vocabulary.
    // Every relationship, media, enum/list, expression and sensitive account
    // field remains review-only until a domain-specific migration is approved.
    private static readonly Dictionary<string, TableMapping> Mappings = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Pais"] = new("reference.Countries", Fields(("Codigo", "Code"), ("Nombre", "Name"), ("Bandera", "FlagImagePath"))),
        ["ACAAcademia"] = new("academy.Academies", Fields(
            ("Codigo", "Code"), ("Nombre", "Name"), ("Descripcion", "Description"), ("Imagen", "LogoPath"), ("Banner", "BannerPath"),
            ("Pais", "CountryId"), ("Propietario", "OwnerUserId"), ("Enlace", "WebsiteUrl"), ("Celular", "MobilePhone"),
            ("NombresContacto", "academy.AcademyContacts.Primary.FirstName"), ("CelularContacto", "academy.AcademyContacts.Primary.MobilePhone"),
            ("CorreoContacto", "academy.AcademyContacts.Primary.Email"), ("TitularCuenta", "academy.AcademyPaymentProfiles.AccountHolder"),
            ("NumeroCuenta", "academy.AcademyPaymentProfiles.AccountNumber"), ("CodigoInterbancario", "academy.AcademyPaymentProfiles.InterbankCode"),
            ("WalletBinance", "academy.AcademyPaymentProfiles.BinanceWallet"), ("FechaInscripcion", "CreatedAtUtc"))),
        ["ACACurso"] = new("academy.Courses", Fields(("Codigo", "Code"), ("Nombre", "Name"), ("Descripcion", "Description"), ("ACAAcademia", "AcademyId"), ("Imagen", "ManagedCourseImage"), ("Banner", "ManagedCourseBanner"))),
        ["ACACursoOfertado"] = new("academy.CourseOfferings", Fields(
            ("ACACurso", "CourseId"), ("FechaInicio", "StartsAtUtc"), ("FechaFin", "EndsAtUtc"), ("Nombre", "Name"), ("Monto", "Amount"),
            ("Docente", "TeacherUserId"), ("EstadoSesion", "Status"), ("TipoPago", "PaymentMode"), ("Enlace", "classroom.ClassroomSessions.MeetingUrl"),
            ("ACAAcademia", "AcademyId"), ("Descripcion", "Description"), ("Horario", "Schedule"), ("CantidadSesiones", "SessionCount"),
            ("FrecuenciaPago", "PaymentFrequency"), ("TipoFrecuenciaPago", "PaymentFrequencyUnit"))),
        ["ACAInscripcion"] = new("academy.Enrollments", Fields(
            ("ACAAlumno", "StudentUserId"), ("ACACursoOfertado", "OfferingId"), ("Estado", "Status"), ("Monto", "Amount"),
            ("EstadoSuscripcion", "payment.EnrollmentSubscriptions.Status"), ("IdSuscripcion", "payment.EnrollmentSubscriptions.ExternalSubscriptionId"),
            ("SesionesDisponibles", "AvailableSessions"), ("Academia", "AcademyId"))),
        ["CTACobranza"] = new("payment.EnrollmentPayments", Fields(
            ("USUUsuario", "StudentUserId"), ("Monto", "Amount"), ("FechaInicio", "SubmittedAtUtc"),
            ("Concepto", "ReviewNote"), ("EstadoPago", "Status"), ("FechaPago", "ReviewedAtUtc"), ("IdPago", "Reference"),
            ("Inscripcion", "EnrollmentId")))
    };

    public static LegacyXmlTableContract Parse(string? xml)
    {
        var inspection = LegacyXmlInspection.Inspect(xml);
        if (!string.Equals(inspection.Kind, "Table", StringComparison.Ordinal)) throw new DomainException("legacy_xml.table_contract_unavailable", "Only a Table XML staging record can expose a contract.");
        using var reader = XmlReader.Create(new StringReader(xml!), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaximumCharacters });
        var document = XDocument.Load(reader, LoadOptions.None);
        var root = document.Root!;
        var rawTableId = Value(root, "Id");
        if (string.IsNullOrWhiteSpace(rawTableId)) throw new DomainException("legacy_xml.invalid_table", "Table XML must have an Id.");
        var tableId = LegacyCompatibilityBoundary.NormalizeKnownTableAlias(rawTableId) ?? rawTableId;
        Mappings.TryGetValue(tableId, out var mapping);
        var columns = root.Element("Columns")?.Elements("Column").Select(column =>
        {
            var sourceId = Value(column, "Id");
            var implementation = Value(column, "Implementation");
            var target = !string.IsNullOrWhiteSpace(sourceId) && mapping?.Fields.TryGetValue(sourceId, out var field) == true ? field : null;
            var isReference = string.Equals(Value(column, "DataType"), "Reference", StringComparison.OrdinalIgnoreCase);
            var needsReview = target is null || !string.Equals(implementation, "Physical", StringComparison.OrdinalIgnoreCase) || isReference || RequiresControlledTranslation(column);
            return new LegacyXmlTableColumn(sourceId, Value(column, "Name"), Value(column, "DataType"), bool.TryParse(Value(column, "Required"), out var required) && required, EmptyToNull(Value(column, "ReferencedTableId")), implementation, target, needsReview);
        }).ToArray() ?? [];
        return new LegacyXmlTableContract(tableId, Value(root, "SingularName"), Value(root, "PluralName"), EmptyToNull(Value(root, "PhysicalName")), mapping?.Target, false, columns);
    }

    private static string Value(XElement element, string name) => element.Element(name)?.Value.Trim() ?? string.Empty;
    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
    private static bool RequiresControlledTranslation(XElement column)
    {
        var dataType = Value(column, "DataType");
        return dataType.Equals("Image", StringComparison.OrdinalIgnoreCase)
            || dataType.Equals("ListOfValues", StringComparison.OrdinalIgnoreCase)
            || dataType.Equals("Reference", StringComparison.OrdinalIgnoreCase);
    }
    private static Dictionary<string, string> Fields(params (string Source, string Target)[] entries) => entries.ToDictionary(entry => entry.Source, entry => entry.Target, StringComparer.OrdinalIgnoreCase);
    private sealed record TableMapping(string Target, IReadOnlyDictionary<string, string> Fields);
}

/// <summary>
/// Boundary for legacy-shaped values. It deliberately recognizes a very small,
/// read-only vocabulary and has no database, workflow, expression or transport
/// execution capability.
/// </summary>
public static class LegacyCompatibilityBoundary
{
    private static readonly string[] CanonicalTableIds = ["Pais", "ACAAcademia", "ACACurso", "ACACursoOfertado", "ACAInscripcion", "CTACobranza"];
    private static readonly HashSet<string> SafeEnvelopeProperties = ["Default", "OutputValue"];
    private static readonly Dictionary<string, HashSet<string>> ApprovedDataTableColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Pais"] = Columns("Codigo", "Nombre", "Bandera"),
        ["ACAAcademia"] = Columns("Codigo", "Nombre", "Descripcion", "Imagen", "Banner", "Pais", "Propietario", "Enlace", "Celular", "NombresContacto", "CelularContacto", "CorreoContacto", "TitularCuenta", "NumeroCuenta", "CodigoInterbancario", "WalletBinance", "FechaInscripcion"),
        ["ACACurso"] = Columns("Codigo", "Nombre", "Descripcion", "ACAAcademia", "Imagen", "Banner"),
        ["ACACursoOfertado"] = Columns("ACACurso", "FechaInicio", "FechaFin", "Nombre", "Monto", "Docente", "EstadoSesion", "TipoPago", "Enlace", "ACAAcademia", "Descripcion", "Horario", "CantidadSesiones", "FrecuenciaPago", "TipoFrecuenciaPago"),
        ["ACAInscripcion"] = Columns("ACAAlumno", "ACACursoOfertado", "Estado", "Monto", "MontoCobranza", "ConceptoCobranza", "EstadoSuscripcion", "IdSuscripcion", "SesionesDisponibles", "Sesiones", "Academia"),
        ["CTACobranza"] = Columns("USUUsuario", "Monto", "FechaInicio", "FechaVencimiento", "Concepto", "EstadoPago", "FechaPago", "IdPago", "Inscripcion", "Sesiones")
    };

    public static string? NormalizeKnownTableAlias(string? value)
    {
        var alias = (value ?? string.Empty).Trim();
        return CanonicalTableIds.SingleOrDefault(id => string.Equals(id, alias, StringComparison.OrdinalIgnoreCase));
    }

    public static LegacyDataTableShape InspectReadOnlyDataTable(string tableAlias, IEnumerable<string>? columns)
    {
        var tableId = NormalizeKnownTableAlias(tableAlias)
            ?? throw new DomainException("legacy_compatibility.unknown_table_alias", "The legacy table alias is not approved for compatibility review.");
        var normalizedColumns = (columns ?? []).Select(column => (column ?? string.Empty).Trim()).ToArray();
        if (normalizedColumns.Length == 0 || normalizedColumns.Any(string.IsNullOrWhiteSpace) || normalizedColumns.Distinct(StringComparer.OrdinalIgnoreCase).Count() != normalizedColumns.Length)
            throw new DomainException("legacy_compatibility.invalid_datatable_shape", "A legacy DataTable review requires unique, non-empty column identifiers.");
        if (normalizedColumns.Any(column => !string.Equals(column, "InternalId", StringComparison.OrdinalIgnoreCase) && !ApprovedDataTableColumns[tableId].Contains(column)))
            throw new DomainException("legacy_compatibility.unapproved_datatable_column", "The legacy DataTable contains a column outside the approved review contract.");
        return new LegacyDataTableShape(tableId, normalizedColumns, true);
    }

    public static LegacyEnvelopeShape NormalizeOutputEnvelope(string? propertyName)
    {
        var property = (propertyName ?? string.Empty).Trim();
        if (!SafeEnvelopeProperties.Contains(property))
            throw new DomainException("legacy_compatibility.unsupported_envelope", "Only the static Default and OutputValue envelope properties can be reviewed.");
        return new LegacyEnvelopeShape("result", property, true);
    }

    public static LegacyCompatibilityError ToSafeError(string? legacyCode)
    {
        var code = string.Equals((legacyCode ?? string.Empty).Trim(), "UNAUTHORIZED", StringComparison.OrdinalIgnoreCase)
            ? "legacy_compatibility.unauthorized"
            : "legacy_compatibility.rejected";
        return new LegacyCompatibilityError(code, "Legacy compatibility request rejected.", "No legacy detail, query, workflow expression or secret is returned.");
    }

    private static HashSet<string> Columns(params string[] values) => new(values.Append("InternalId"), StringComparer.OrdinalIgnoreCase);
}

public sealed record LegacyDataTableShape(string TableId, IReadOnlyCollection<string> Columns, bool RequiresManualReview);
public sealed record LegacyEnvelopeShape(string ModernPropertyName, string LegacyPropertyName, bool RequiresManualReview);
public sealed record LegacyCompatibilityError(string Code, string Title, string Detail);
