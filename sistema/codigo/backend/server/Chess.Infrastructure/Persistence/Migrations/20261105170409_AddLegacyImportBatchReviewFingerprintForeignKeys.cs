using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportBatchReviewFingerprintForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.AlterColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AlterColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_LegacyXmlTableMappingReviews_Id_ContentSha256",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "Id", "ContentSha256" });

            // Existing local batches were created before the reviewed-contract
            // fingerprint was persisted. The legacy source is never queried here:
            // the deterministic backfill uses only the already-local review row.
            migrationBuilder.Sql("""
                UPDATE batch
                SET [MappingReviewContentSha256] = review.[ContentSha256]
                FROM [migration].[LegacyCountryImportBatches] AS batch
                INNER JOIN [migration].[LegacyXmlTableMappingReviews] AS review
                    ON review.[Id] = batch.[MappingReviewId];
                UPDATE batch
                SET [MappingReviewContentSha256] = review.[ContentSha256]
                FROM [migration].[LegacyAcademyImportBatches] AS batch
                INNER JOIN [migration].[LegacyXmlTableMappingReviews] AS review
                    ON review.[Id] = batch.[MappingReviewId];
                UPDATE batch
                SET [MappingReviewContentSha256] = review.[ContentSha256]
                FROM [migration].[LegacyCourseImportBatches] AS batch
                INNER JOIN [migration].[LegacyXmlTableMappingReviews] AS review
                    ON review.[Id] = batch.[MappingReviewId];
                """);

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LegacyXmlTableMappingReviews_Id_ContentSha256",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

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

            migrationBuilder.AlterColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "MappingReviewId",
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "MappingReviewId",
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "MappingReviewId",
                principalSchema: "migration",
                principalTable: "LegacyXmlTableMappingReviews",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
