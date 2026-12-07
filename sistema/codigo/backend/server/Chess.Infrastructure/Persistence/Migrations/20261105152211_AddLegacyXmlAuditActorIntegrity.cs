using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyXmlAuditActorIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlTableMappingReviews_ReviewedByUserId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlStaging_UploadedByUserId",
                schema: "migration",
                table: "LegacyXmlStaging",
                column: "UploadedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyXmlStaging_Users_UploadedByUserId",
                schema: "migration",
                table: "LegacyXmlStaging",
                column: "UploadedByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyXmlTableMappingReviews_Users_ReviewedByUserId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                column: "ReviewedByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyXmlStaging_Users_UploadedByUserId",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyXmlTableMappingReviews_Users_ReviewedByUserId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyXmlTableMappingReviews_ReviewedByUserId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyXmlStaging_UploadedByUserId",
                schema: "migration",
                table: "LegacyXmlStaging");
        }
    }
}
