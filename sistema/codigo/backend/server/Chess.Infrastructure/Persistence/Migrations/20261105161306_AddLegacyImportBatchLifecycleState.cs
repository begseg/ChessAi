using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportBatchLifecycleState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LifecycleState",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<string>(
                name: "LifecycleState",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            migrationBuilder.AddColumn<string>(
                name: "LifecycleState",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Active");

            // Preserve the only unambiguous historical state under the former
            // timestamp-derived rule. Equal timestamps were already interpreted
            // as Active; future transitions use the explicit state instead.
            migrationBuilder.Sql("""
                UPDATE [migration].[LegacyCountryImportBatches]
                SET [LifecycleState] = N'Reverted'
                WHERE [RevertedAtUtc] IS NOT NULL
                  AND ([RestoredAtUtc] IS NULL OR [RevertedAtUtc] > [RestoredAtUtc]);

                UPDATE [migration].[LegacyAcademyImportBatches]
                SET [LifecycleState] = N'Reverted'
                WHERE [RevertedAtUtc] IS NOT NULL
                  AND ([RestoredAtUtc] IS NULL OR [RevertedAtUtc] > [RestoredAtUtc]);

                UPDATE [migration].[LegacyCourseImportBatches]
                SET [LifecycleState] = N'Reverted'
                WHERE [RevertedAtUtc] IS NOT NULL
                  AND ([RestoredAtUtc] IS NULL OR [RevertedAtUtc] > [RestoredAtUtc]);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_LifecycleState",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "LifecycleState");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_LifecycleState",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "LifecycleState");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_LifecycleState",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "LifecycleState");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_LifecycleState",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_LifecycleState",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_LifecycleState",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropColumn(
                name: "LifecycleState",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropColumn(
                name: "LifecycleState",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "LifecycleState",
                schema: "migration",
                table: "LegacyAcademyImportBatches");
        }
    }
}
