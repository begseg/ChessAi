using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyXmlReviewFingerprintIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.DropForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId", schema: "migration", table: "LegacyXmlTableMappingReviews");
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId", schema: "migration", table: "LegacyWorkflowDispositionReviews");
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.AddUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256", schema: "migration", table: "LegacyXmlStaging", columns: new[] { "Id", "ContentSha256" });
            migrationBuilder.CreateIndex(name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews", columns: new[] { "StagingId", "ContentSha256" });
            migrationBuilder.CreateIndex(name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowDispositionReviews", columns: new[] { "StagingId", "ContentSha256" });
            migrationBuilder.CreateIndex(name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews", columns: new[] { "StagingId", "ContentSha256" });

            migrationBuilder.AddForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews", columns: new[] { "StagingId", "ContentSha256" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256" }, onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowDispositionReviews", columns: new[] { "StagingId", "ContentSha256" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256" }, onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews", columns: new[] { "StagingId", "ContentSha256" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256" }, onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews");
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowDispositionReviews");
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews");
            migrationBuilder.DropIndex(name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews");
            migrationBuilder.DropIndex(name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowDispositionReviews");
            migrationBuilder.DropIndex(name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews");
            migrationBuilder.DropUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256", schema: "migration", table: "LegacyXmlStaging");
            migrationBuilder.AddForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId", schema: "migration", table: "LegacyXmlTableMappingReviews", column: "StagingId", principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId", schema: "migration", table: "LegacyWorkflowDispositionReviews", column: "StagingId", principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews", column: "StagingId", principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropColumn(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropColumn(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "MappingReviewContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches");
        }
    }
}
