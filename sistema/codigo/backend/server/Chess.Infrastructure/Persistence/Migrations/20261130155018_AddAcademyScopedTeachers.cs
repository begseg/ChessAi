using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademyScopedTeachers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsTeacher",
                schema: "academy",
                table: "AcademyMemberships",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                INSERT INTO [academy].[AcademyMemberships]
                    ([Id], [AcademyId], [UserId], [JoinedAtUtc], [LeftAtUtc], [IsTeacher])
                SELECT NEWID(), offering.[AcademyId], offering.[TeacherUserId], MIN(academy.[CreatedAtUtc]), NULL, CAST(1 AS bit)
                FROM [academy].[CourseOfferings] offering
                INNER JOIN [academy].[Academies] academy ON academy.[Id] = offering.[AcademyId]
                LEFT JOIN [academy].[AcademyMemberships] membership
                    ON membership.[AcademyId] = offering.[AcademyId]
                    AND membership.[UserId] = offering.[TeacherUserId]
                WHERE offering.[TeacherUserId] <> academy.[OwnerUserId]
                    AND membership.[Id] IS NULL
                GROUP BY offering.[AcademyId], offering.[TeacherUserId];

                UPDATE membership
                SET membership.[IsTeacher] = CAST(1 AS bit), membership.[LeftAtUtc] = NULL
                FROM [academy].[AcademyMemberships] membership
                WHERE EXISTS
                (
                    SELECT 1
                    FROM [academy].[CourseOfferings] offering
                    INNER JOIN [academy].[Academies] academy ON academy.[Id] = offering.[AcademyId]
                    WHERE offering.[AcademyId] = membership.[AcademyId]
                        AND offering.[TeacherUserId] = membership.[UserId]
                        AND offering.[TeacherUserId] <> academy.[OwnerUserId]
                );
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AcademyMemberships_AcademyId_IsTeacher_LeftAtUtc",
                schema: "academy",
                table: "AcademyMemberships",
                columns: new[] { "AcademyId", "IsTeacher", "LeftAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AcademyMemberships_AcademyId_IsTeacher_LeftAtUtc",
                schema: "academy",
                table: "AcademyMemberships");

            migrationBuilder.DropColumn(
                name: "IsTeacher",
                schema: "academy",
                table: "AcademyMemberships");
        }
    }
}
