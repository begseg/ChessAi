using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeterministicTableMappingReviewOrdering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyXmlTableMappingReviews_StagingId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.AddColumn<long>(
                name: "ReviewOrder",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyWorkflowReviewOrder]");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlTableMappingReviews_StagingId_ReviewOrder",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "StagingId", "ReviewOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyXmlTableMappingReviews_StagingId_ReviewOrder",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropColumn(
                name: "ReviewOrder",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlTableMappingReviews_StagingId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "StagingId", "CreatedAtUtc" });
        }
    }
}
