using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeterministicLegacyXmlStagingOrdering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyXmlStaging_CreatedAtUtc",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.CreateSequence(
                name: "LegacyXmlStagingOrder",
                schema: "migration");

            migrationBuilder.AddColumn<long>(
                name: "StagingOrder",
                schema: "migration",
                table: "LegacyXmlStaging",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyXmlStagingOrder]");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlStaging_StagingOrder",
                schema: "migration",
                table: "LegacyXmlStaging",
                column: "StagingOrder");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyXmlStaging_StagingOrder",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropColumn(
                name: "StagingOrder",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropSequence(
                name: "LegacyXmlStagingOrder",
                schema: "migration");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlStaging_CreatedAtUtc",
                schema: "migration",
                table: "LegacyXmlStaging",
                column: "CreatedAtUtc");
        }
    }
}
