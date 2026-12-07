using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportBatchCompletionChronologyConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCourseImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCountryImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyAcademyImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCourseImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                sql: "[TotalRows] BETWEEN 1 AND 10000 AND [ImportedRows] >= 0 AND [SkippedRows] >= 0 AND [QuarantinedRows] >= 0 AND [ImportedRows] + [SkippedRows] + [QuarantinedRows] = [TotalRows] AND [CompletedAtUtc] IS NOT NULL AND [CompletedAtUtc] >= [CreatedAtUtc]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCountryImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                sql: "[TotalRows] BETWEEN 1 AND 10000 AND [ImportedRows] >= 0 AND [SkippedRows] >= 0 AND [QuarantinedRows] >= 0 AND [ImportedRows] + [SkippedRows] + [QuarantinedRows] = [TotalRows] AND [CompletedAtUtc] IS NOT NULL AND [CompletedAtUtc] >= [CreatedAtUtc]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyAcademyImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                sql: "[TotalRows] BETWEEN 1 AND 10000 AND [ImportedRows] >= 0 AND [SkippedRows] >= 0 AND [QuarantinedRows] >= 0 AND [ImportedRows] + [SkippedRows] + [QuarantinedRows] = [TotalRows] AND [CompletedAtUtc] IS NOT NULL AND [CompletedAtUtc] >= [CreatedAtUtc]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCourseImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCountryImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyAcademyImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCourseImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                sql: "[TotalRows] BETWEEN 1 AND 10000 AND [ImportedRows] >= 0 AND [SkippedRows] >= 0 AND [QuarantinedRows] >= 0 AND [ImportedRows] + [SkippedRows] + [QuarantinedRows] = [TotalRows] AND [CompletedAtUtc] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyCountryImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                sql: "[TotalRows] BETWEEN 1 AND 10000 AND [ImportedRows] >= 0 AND [SkippedRows] >= 0 AND [QuarantinedRows] >= 0 AND [ImportedRows] + [SkippedRows] + [QuarantinedRows] = [TotalRows] AND [CompletedAtUtc] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyAcademyImportBatches_ReconciledCounts",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                sql: "[TotalRows] BETWEEN 1 AND 10000 AND [ImportedRows] >= 0 AND [SkippedRows] >= 0 AND [QuarantinedRows] >= 0 AND [ImportedRows] + [SkippedRows] + [QuarantinedRows] = [TotalRows] AND [CompletedAtUtc] IS NOT NULL");
        }
    }
}
