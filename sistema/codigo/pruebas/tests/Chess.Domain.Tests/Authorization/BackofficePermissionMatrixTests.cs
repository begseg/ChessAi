using Chess.Application.Authorization;
using Chess.Domain.Identity;

namespace Chess.Domain.Tests.Authorization;

public sealed class BackofficePermissionMatrixTests
{
    [Fact]
    public void AcademyOwner_CanOperateScopedAcademyResources_ButNotTechnicalOrDeleteActions()
    {
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.AcademyOwner, BackofficeResource.Course, BackofficeAction.Create));
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.AcademyOwner, BackofficeResource.Offering, BackofficeAction.Publish));
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.AcademyOwner, BackofficeResource.Payment, BackofficeAction.Review));
        Assert.False(BackofficePermissionMatrix.Allows(SystemRole.AcademyOwner, BackofficeResource.SystemOperations, BackofficeAction.Operate));
        Assert.False(BackofficePermissionMatrix.Allows(SystemRole.AcademyOwner, BackofficeResource.Academy, BackofficeAction.Delete));
    }

    [Fact]
    public void Teacher_CanOperateAssignedTeachingResources_ButCannotReviewPayments()
    {
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.Teacher, BackofficeResource.Teaching, BackofficeAction.Operate));
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.Teacher, BackofficeResource.Classroom, BackofficeAction.Read));
        Assert.False(BackofficePermissionMatrix.Allows(SystemRole.Teacher, BackofficeResource.Payment, BackofficeAction.Review));
    }

    [Fact]
    public void Matrix_ExposesOnlyTheActionsDeclaredForEachProfile()
    {
        var ownerCourseActions = BackofficePermissionMatrix.AllowedActions([SystemRole.AcademyOwner], BackofficeResource.Course);
        Assert.Contains(BackofficeAction.Create, ownerCourseActions);
        Assert.Contains(BackofficeAction.Publish, ownerCourseActions);
        Assert.DoesNotContain(BackofficeAction.Delete, ownerCourseActions);

        var teacherEnrollmentActions = BackofficePermissionMatrix.AllowedActions([SystemRole.Teacher], BackofficeResource.Enrollment);
        Assert.Equal([BackofficeAction.Read], teacherEnrollmentActions);

        var architectActions = BackofficePermissionMatrix.AllowedActions([SystemRole.Architect], BackofficeResource.SystemOperations);
        Assert.Equal(Enum.GetValues<BackofficeAction>(), architectActions);

        var userDirectoryActions = BackofficePermissionMatrix.AllowedActions([SystemRole.OperationsAssistant], BackofficeResource.UserAdministration);
        Assert.Equal([BackofficeAction.Read], userDirectoryActions);
    }

    [Fact]
    public void AdministratorAndArchitect_HaveGlobalCapabilities_AndPlayerHasNone()
    {
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.Administrator, BackofficeResource.LegacyMigration, BackofficeAction.Operate));
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.Administrator, BackofficeResource.UserAdministration, BackofficeAction.Edit));
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.Architect, BackofficeResource.LegacyMigration, BackofficeAction.Operate));
        Assert.True(BackofficePermissionMatrix.Allows(SystemRole.Architect, BackofficeResource.UserAdministration, BackofficeAction.Edit));
        Assert.False(BackofficePermissionMatrix.Allows(SystemRole.Player, BackofficeResource.Academy, BackofficeAction.Read));
    }
}
