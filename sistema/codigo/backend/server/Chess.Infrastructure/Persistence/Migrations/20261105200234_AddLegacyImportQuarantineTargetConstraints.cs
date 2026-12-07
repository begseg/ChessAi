using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportQuarantineTargetConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCourseImportRows_QuarantineTarget",
                schema: "migration",
                table: "LegacyCourseImportRows",
                sql: "[Disposition] <> 'Quarantined' OR [TargetCourseId] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCountryImportRows_QuarantineTarget",
                schema: "migration",
                table: "LegacyCountryImportRows",
                sql: "[Disposition] <> 'Quarantined' OR [TargetCountryId] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyAcademyImportRows_QuarantineTarget",
                schema: "migration",
                table: "LegacyAcademyImportRows",
                sql: "[Disposition] <> 'Quarantined' OR [TargetAcademyId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCourseImportRows_QuarantineTarget",
                schema: "migration",
                table: "LegacyCourseImportRows");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCountryImportRows_QuarantineTarget",
                schema: "migration",
                table: "LegacyCountryImportRows");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyAcademyImportRows_QuarantineTarget",
                schema: "migration",
                table: "LegacyAcademyImportRows");
        }
    }
}
