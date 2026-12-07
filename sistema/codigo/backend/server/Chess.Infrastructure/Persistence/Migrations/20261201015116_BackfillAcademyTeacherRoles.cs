using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class BackfillAcademyTeacherRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                ;WITH CandidateTeachers AS
                (
                    SELECT membership.[UserId]
                    FROM [academy].[AcademyMemberships] AS membership
                    WHERE membership.[IsTeacher] = 1 AND membership.[LeftAtUtc] IS NULL

                    UNION

                    SELECT offering.[TeacherUserId]
                    FROM [academy].[CourseOfferings] AS offering
                )
                INSERT INTO [identity].[UserRoles] ([Id], [UserId], [Role], [AssignedAtUtc])
                SELECT NEWID(), candidate.[UserId], N'Teacher', SYSUTCDATETIME()
                FROM CandidateTeachers AS candidate
                INNER JOIN [identity].[Users] AS account ON account.[Id] = candidate.[UserId] AND account.[IsActive] = 1
                WHERE NOT EXISTS
                (
                    SELECT 1
                    FROM [identity].[UserRoles] AS role
                    WHERE role.[UserId] = candidate.[UserId] AND role.[Role] = N'Teacher'
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // No se eliminan roles en reversa: un rol Teacher puede haber sido
            // otorgado además por administración y no conserva procedencia.
        }
    }
}
