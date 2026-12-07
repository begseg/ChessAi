namespace Chess.Domain.Identity;

public enum SystemRole
{
    Player = 1,
    Student = 2,
    Teacher = 3,
    AcademyOwner = 4,
    Administrator = 5,
    General = 6,
    Architect = 7,
    OperationsAssistant = 8,
    DeveloperAdministrator = 9
}

/// <summary>
/// Compatibility boundary for the historic development role. New assignments
/// and all session projections use Architect; DeveloperAdministrator remains
/// only so existing local assignments can be read and safely consolidated.
/// </summary>
public static class SystemRoleCompatibility
{
    public static SystemRole Normalize(SystemRole role) => role == SystemRole.DeveloperAdministrator ? SystemRole.Architect : role;
    public static bool IsRetired(SystemRole role) => role == SystemRole.DeveloperAdministrator;
    public static string CanonicalName(SystemRole role) => Normalize(role).ToString();
}
