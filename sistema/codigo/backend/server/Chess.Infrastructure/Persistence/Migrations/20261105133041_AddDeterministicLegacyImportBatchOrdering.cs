using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeterministicLegacyImportBatchOrdering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.CreateSequence(
                name: "LegacyImportBatchOrder",
                schema: "migration");

            migrationBuilder.AddColumn<long>(
                name: "BatchOrder",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyImportBatchOrder]");

            migrationBuilder.AddColumn<long>(
                name: "BatchOrder",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyImportBatchOrder]");

            migrationBuilder.AddColumn<long>(
                name: "BatchOrder",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyImportBatchOrder]");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_BatchOrder",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "BatchOrder");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_BatchOrder",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "BatchOrder");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_BatchOrder",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "BatchOrder");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_BatchOrder",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_BatchOrder",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_BatchOrder",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropColumn(
                name: "BatchOrder",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropColumn(
                name: "BatchOrder",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "BatchOrder",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropSequence(
                name: "LegacyImportBatchOrder",
                schema: "migration");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "CreatedAtUtc");
        }
    }
}
