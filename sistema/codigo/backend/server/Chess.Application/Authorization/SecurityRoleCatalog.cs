using Chess.Domain.Identity;

namespace Chess.Application.Authorization;

/// <summary>
/// Built-in security roles. Their codes drive server policies and therefore are
/// intentionally immutable at runtime; membership is managed separately.
/// </summary>
public sealed record SecurityRoleDefinition(SystemRole Role, string Name, string Description, bool IsBaseRole);

public static class SecurityRoleCatalog
{
    private static readonly IReadOnlyDictionary<SystemRole, SecurityRoleDefinition> Definitions =
        new Dictionary<SystemRole, SecurityRoleDefinition>
        {
            [SystemRole.Player] = new(SystemRole.Player, "Jugador", "Acceso base a la experiencia de juego.", true),
            [SystemRole.General] = new(SystemRole.General, "General", "Acceso base a la gestión personal.", true),
            [SystemRole.Student] = new(SystemRole.Student, "Alumno", "Acceso a cursos, aula y progreso asignado.", false),
            [SystemRole.Teacher] = new(SystemRole.Teacher, "Docente", "Operación de docencia y aula asignada.", false),
            [SystemRole.AcademyOwner] = new(SystemRole.AcademyOwner, "Propietario de academia", "Administración de recursos de sus academias.", false),
            [SystemRole.OperationsAssistant] = new(SystemRole.OperationsAssistant, "Asistente operativo", "Consulta operativa de usuarios, sin edición de cuentas ni roles.", false),
            [SystemRole.Architect] = new(SystemRole.Architect, "Arquitecto", "Administración global de la plataforma y operación técnica para desarrollo.", false),
            [SystemRole.Administrator] = new(SystemRole.Administrator, "Administrador", "Administración global, identidad y seguridad.", false),
        };

    // Player is an internal game capability and Admin Dev was consolidated into
    // Architect. Neither is an assignable BackOffice role.
    public static IReadOnlyCollection<SecurityRoleDefinition> All => Definitions.Values
        .Where(item => item.Role != SystemRole.Player)
        .OrderBy(item => item.Name, StringComparer.Ordinal).ToArray();

    public static SecurityRoleDefinition Get(SystemRole role) => Definitions[SystemRoleCompatibility.Normalize(role)];
}
