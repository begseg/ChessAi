using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportBatchContractTypeIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.AddColumn<string>(
                name: "MappingReviewTableId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "ACACurso");

            migrationBuilder.AddColumn<string>(
                name: "MappingReviewTableId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "Pais");

            migrationBuilder.AddColumn<string>(
                name: "MappingReviewTableId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "ACAAcademia");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.DropColumn(
                name: "MappingReviewTableId",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropColumn(
                name: "MappingReviewTableId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "MappingReviewTableId",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256" });

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId_MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                columns: new[] { "MappingReviewId", "MappingReviewContentSha256" },
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumns: new[] { "Id", "ContentSha256" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
