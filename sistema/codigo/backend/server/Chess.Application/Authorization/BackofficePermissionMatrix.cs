using Chess.Domain.Identity;

namespace Chess.Application.Authorization;

/// <summary>
/// Canonical backoffice capabilities. Scope (academy, offering or session) is
/// resolved separately by the owning resource service; this matrix decides
/// whether a role may attempt that action at all.
/// </summary>
public enum BackofficeResource
{
    Academy,
    Course,
    CourseContent,
    Offering,
    Enrollment,
    Classroom,
    Payment,
    ClassroomRecording,
    Teaching,
    ContentCatalog,
    UserAdministration,
    Appearance,
    Tournament,
    GameOperations,
    Audit,
    LegacyMigration,
    SystemOperations
}

public enum BackofficeAction { Read, Create, Edit, Publish, Withdraw, Delete, Operate, Review }

public static class BackofficePermissionMatrix
{
    private static readonly BackofficeAction[] AllActions = Enum.GetValues<BackofficeAction>();

    private static readonly HashSet<BackofficeResource> OwnerManageResources =
    [BackofficeResource.Academy, BackofficeResource.Course, BackofficeResource.CourseContent, BackofficeResource.Offering, BackofficeResource.Tournament];

    private static readonly HashSet<BackofficeResource> OwnerOperateResources =
    [BackofficeResource.Enrollment, BackofficeResource.Classroom, BackofficeResource.ClassroomRecording];

    public static bool Allows(IEnumerable<SystemRole> roles, BackofficeResource resource, BackofficeAction action) =>
        roles.Any(role => Allows(role, resource, action));

    public static bool Allows(SystemRole role, BackofficeResource resource, BackofficeAction action)
    {
        if (role == SystemRole.Administrator || SystemRoleCompatibility.Normalize(role) == SystemRole.Architect) return true;

        if (role == SystemRole.AcademyOwner)
            return OwnerAllows(resource, action);

        if (role == SystemRole.Teacher) return TeacherAllows(resource, action);

        if (role == SystemRole.OperationsAssistant)
            return resource == BackofficeResource.UserAdministration && action == BackofficeAction.Read;

        return false;
    }

    public static IReadOnlyCollection<BackofficeAction> AllowedActions(IEnumerable<SystemRole> roles, BackofficeResource resource) =>
        AllActions.Where(action => Allows(roles, resource, action)).ToArray();

    private static bool OwnerAllows(BackofficeResource resource, BackofficeAction action)
    {
        if (OwnerManageResources.Contains(resource))
            return action is BackofficeAction.Read or BackofficeAction.Create or BackofficeAction.Edit or BackofficeAction.Publish or BackofficeAction.Withdraw or BackofficeAction.Operate;

        if (OwnerOperateResources.Contains(resource))
            return action is BackofficeAction.Read or BackofficeAction.Create or BackofficeAction.Edit or BackofficeAction.Operate or BackofficeAction.Review;

        return resource == BackofficeResource.Payment && action is BackofficeAction.Read or BackofficeAction.Review;
    }

    private static bool TeacherAllows(BackofficeResource resource, BackofficeAction action) =>
        (resource, action) switch
        {
            (BackofficeResource.Teaching, BackofficeAction.Read or BackofficeAction.Operate or BackofficeAction.Review) => true,
            (BackofficeResource.Classroom, BackofficeAction.Read or BackofficeAction.Operate) => true,
            (BackofficeResource.Course or BackofficeResource.CourseContent or BackofficeResource.Offering or BackofficeResource.Enrollment, BackofficeAction.Read) => true,
            _ => false
        };
}
