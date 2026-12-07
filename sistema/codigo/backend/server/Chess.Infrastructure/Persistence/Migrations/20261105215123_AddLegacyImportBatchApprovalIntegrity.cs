using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportBatchApprovalIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LegacyXmlTableMappingReviews_Id_ContentSha256_TableId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.AddColumn<bool>(
                name: "MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_LegacyXmlTableMappingReviews_Id_ContentSha256_TableId_IsApproved",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "Id", "ContentSha256", "TableId", "IsApproved" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved" });

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_Mapp~",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256", "TableId", "IsApproved" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_Mapp~",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256", "TableId", "IsApproved" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_Mappi~",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId", "MappingReviewIsApproved" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256", "TableId", "IsApproved" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_Mapp~",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_Mapp~",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_Mappi~",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LegacyXmlTableMappingReviews_Id_ContentSha256_TableId_IsApproved",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId_MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropColumn(
                name: "MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropColumn(
                name: "MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "MappingReviewIsApproved",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_LegacyXmlTableMappingReviews_Id_ContentSha256_TableId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "Id", "ContentSha256", "TableId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId" });

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256", "TableId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256", "TableId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256_MappingReviewTableId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256", "MappingReviewTableId" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256", "TableId" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
