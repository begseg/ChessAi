using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeterministicLegacyImportRowOrdering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "LegacyImportRowOrder",
                schema: "migration");

            migrationBuilder.AddColumn<long>(
                name: "RowOrder",
                schema: "migration",
                table: "LegacyCourseImportRows",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyImportRowOrder]");

            migrationBuilder.AddColumn<long>(
                name: "RowOrder",
                schema: "migration",
                table: "LegacyCountryImportRows",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyImportRowOrder]");

            migrationBuilder.AddColumn<long>(
                name: "RowOrder",
                schema: "migration",
                table: "LegacyAcademyImportRows",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyImportRowOrder]");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportRows_BatchId_RowOrder",
                schema: "migration",
                table: "LegacyCourseImportRows",
                columns: new[] { "BatchId", "RowOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportRows_BatchId_RowOrder",
                schema: "migration",
                table: "LegacyCountryImportRows",
                columns: new[] { "BatchId", "RowOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportRows_BatchId_RowOrder",
                schema: "migration",
                table: "LegacyAcademyImportRows",
                columns: new[] { "BatchId", "RowOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportRows_BatchId_RowOrder",
                schema: "migration",
                table: "LegacyCourseImportRows");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportRows_BatchId_RowOrder",
                schema: "migration",
                table: "LegacyCountryImportRows");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportRows_BatchId_RowOrder",
                schema: "migration",
                table: "LegacyAcademyImportRows");

            migrationBuilder.DropColumn(
                name: "RowOrder",
                schema: "migration",
                table: "LegacyCourseImportRows");

            migrationBuilder.DropColumn(
                name: "RowOrder",
                schema: "migration",
                table: "LegacyCountryImportRows");

            migrationBuilder.DropColumn(
                name: "RowOrder",
                schema: "migration",
                table: "LegacyAcademyImportRows");

            migrationBuilder.DropSequence(
                name: "LegacyImportRowOrder",
                schema: "migration");
        }
    }
}
