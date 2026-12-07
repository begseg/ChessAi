using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportImportedTargetConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCourseImportRows_ImportedTarget",
                schema: "migration",
                table: "LegacyCourseImportRows",
                sql: "[Disposition] <> 'Imported' OR [TargetCourseId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCountryImportRows_ImportedTarget",
                schema: "migration",
                table: "LegacyCountryImportRows",
                sql: "[Disposition] <> 'Imported' OR [TargetCountryId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyAcademyImportRows_ImportedTarget",
                schema: "migration",
                table: "LegacyAcademyImportRows",
                sql: "[Disposition] <> 'Imported' OR [TargetAcademyId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCourseImportRows_ImportedTarget",
                schema: "migration",
                table: "LegacyCourseImportRows");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCountryImportRows_ImportedTarget",
                schema: "migration",
                table: "LegacyCountryImportRows");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyAcademyImportRows_ImportedTarget",
                schema: "migration",
                table: "LegacyAcademyImportRows");
        }
    }
}
