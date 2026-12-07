using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportBatchApprovalConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCourseImportBatches_MappingReviewApproved",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                sql: "[MappingReviewIsApproved] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCountryImportBatches_MappingReviewApproved",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                sql: "[MappingReviewIsApproved] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyAcademyImportBatches_MappingReviewApproved",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                sql: "[MappingReviewIsApproved] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCourseImportBatches_MappingReviewApproved",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCountryImportBatches_MappingReviewApproved",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyAcademyImportBatches_MappingReviewApproved",
                schema: "migration",
                table: "LegacyAcademyImportBatches");
        }
    }
}
