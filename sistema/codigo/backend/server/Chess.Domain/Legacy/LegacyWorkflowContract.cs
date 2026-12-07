using System.Xml;
using System.Xml.Linq;
using Chess.Domain.Common;

namespace Chess.Domain.Legacy;

public sealed record LegacyWorkflowActivity(string Id, string Name, string Type, string? Mode, string? StoredProcedureName, IReadOnlyCollection<string> InputNames, bool RequiresManualReplacement);
public sealed record LegacyWorkflowReplacement(string ModernOperation, string? ModernRoute, string Status, string Note);
public sealed record LegacyWorkflowContract(string WorkflowId, string Name, IReadOnlyCollection<string> AllowedInvokers, IReadOnlyCollection<string> OutputNames, IReadOnlyCollection<LegacyWorkflowActivity> Activities, bool RequiresManualReplacement, LegacyWorkflowReplacement? ModernReplacement);

/// <summary>Extracts a review contract from a quarantined legacy workflow; it never evaluates an expression or activity.</summary>
public static class LegacyWorkflowContractParser
{
    private const int MaximumCharacters = 1_000_000;
    private static readonly HashSet<string> ExecutableActivityTypes = ["StoredProcedure", "SXPSelect", "SXPInsert", "SXPUpdate", "SXPExecuteSQL", "ExecuteJS"];
    private static readonly Dictionary<string, LegacyWorkflowReplacement> ModernReplacements = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CrearDesafio"] = new("Desafío directo", "POST /api/v1/game-challenges", "Implemented", "El alcance moderno usa rival específico y ajedrez estándar; no interpreta filtros Evolver."),
        ["TomarDesafio"] = new("Aceptar desafío", "POST /api/v1/game-challenges/{challengeId}/accept", "Implemented", "La aceptación crea una partida moderna autorizada."),
        ["TomarDesafioAutomatico"] = new("Aceptar desafío", "POST /api/v1/game-challenges/{challengeId}/accept", "Implemented", "El emparejamiento automático se reemplaza por los servicios modernos de cola y desafío."),
        ["CancelarDesafio"] = new("Cancelar desafío", "POST /api/v1/game-challenges/{challengeId}/cancel", "Implemented", "La cancelación es idempotente y autorizada al creador."),
        ["InscribirGrupo"] = new("Matrícula pública", "POST /api/v1/learning/academy-offerings/{offeringId}/enroll", "Implemented", "La oferta pública valida cupo, propietario/docente y términos tipados."),
        ["SalirAcademia"] = new("Cancelar matrícula", "POST /api/v1/learning/academy-offerings/{offeringId}/cancel-enrollment", "Implemented", "La baja se permite antes del inicio y sin asistencia registrada."),
        ["RegistrarEjercicioUsuario"] = new("Intento de entrenamiento", "POST /api/v1/training/puzzles/{puzzleId}/attempts", "Implemented", "El intento usa una solución validada por reglas de ajedrez, no SQL dinámico."),
        ["ObtenerDetallePartida"] = new("Detalle de partida", "GET /api/v1/games/{gameId}", "Implemented", "La partida, jugadores y movimientos se proyectan desde el agregado moderno."),
        ["FinalizarPartidaConElo"] = new("Cierre y Elo", "POST /api/v1/games/{gameId}/moves | resign", "Implemented", "El cierre autoritativo liquida Elo dentro del flujo de partida; no se expone una rutina libre."),
        ["WFJson1"] = new("Webhook de pagos", null, "Deferred", "El sandbox/proveedor de pagos se implementará al final, conforme a la prioridad acordada.")
    };

    public static LegacyWorkflowContract Parse(string? xml)
    {
        var inspection = LegacyXmlInspection.Inspect(xml);
        if (!string.Equals(inspection.Kind, "Workflow", StringComparison.Ordinal))
            throw new DomainException("legacy_workflow.contract_unavailable", "Only a Workflow XML staging record can expose a workflow contract.");

        using var reader = XmlReader.Create(new StringReader(xml!), new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaximumCharacters });
        var document = XDocument.Load(reader, LoadOptions.None);
        var root = document.Root!;
        var workflowId = Attribute(root, "Id");
        if (string.IsNullOrWhiteSpace(workflowId))
            throw new DomainException("legacy_workflow.invalid", "Workflow XML must declare an Id.");

        var activities = root.Descendants("Activity")
            .Where(activity => !string.IsNullOrWhiteSpace(Attribute(activity, "Id")))
            .Select(activity =>
            {
                var type = Attribute(activity, "Type");
                var inputs = activity.Elements()
                    .Where(element => element.Name.LocalName is "DeclaredParameters" or "DynamicParameters")
                    .Descendants("ProcessValue")
                    .Select(value => Attribute(value, "Name"))
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();
                return new LegacyWorkflowActivity(Attribute(activity, "Id"), Attribute(activity, "Name"), type, EmptyToNull(Attribute(activity, "Mode")), EmptyToNull(Attribute(activity, "StoredProcedureName")), inputs, inspection.IsQuarantined || ExecutableActivityTypes.Contains(type));
            })
            .ToArray();
        var outputs = root.Descendants("DeclaredOutput").Descendants("ProcessValue")
            .Select(value => Attribute(value, "Name"))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var allowedInvokers = Attribute(root, "AllowedInvokers").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        ModernReplacements.TryGetValue(workflowId, out var replacement);
        return new LegacyWorkflowContract(workflowId, Attribute(root, "Name"), allowedInvokers, outputs, activities, true, replacement);
    }

    private static string Attribute(XElement element, string name) => element.Attribute(name)?.Value.Trim() ?? string.Empty;
    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
