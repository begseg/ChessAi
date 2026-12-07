using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyWorkflowReviewContractIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews");
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowDispositionReviews");
            migrationBuilder.DropIndex(name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews");
            migrationBuilder.DropIndex(name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowDispositionReviews");
            migrationBuilder.DropUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256_Kind", schema: "migration", table: "LegacyXmlStaging");
            migrationBuilder.DropCheckConstraint(name: "CK_LegacyXmlStaging_TableContractAnchor", schema: "migration", table: "LegacyXmlStaging");
            migrationBuilder.AddColumn<string>(name: "WorkflowContractId", schema: "migration", table: "LegacyXmlStaging", type: "nvarchar(300)", maxLength: 300, nullable: false, defaultValue: "");
            migrationBuilder.Sql("UPDATE [migration].[LegacyXmlStaging] SET [WorkflowContractId] = ISNULL([Identifier], '') WHERE [Kind] = 'Workflow';");
            migrationBuilder.AddUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256_WorkflowContractId", schema: "migration", table: "LegacyXmlStaging", columns: new[] { "Id", "ContentSha256", "WorkflowContractId" });
            migrationBuilder.AddCheckConstraint(name: "CK_LegacyXmlStaging_ContractAnchors", schema: "migration", table: "LegacyXmlStaging", sql: "([Kind] = 'Table' AND [TableContractId] = ISNULL([Identifier], '') AND [WorkflowContractId] = '') OR ([Kind] = 'Workflow' AND [TableContractId] = '' AND [WorkflowContractId] = ISNULL([Identifier], '')) OR ([Kind] NOT IN ('Table', 'Workflow') AND [TableContractId] = '' AND [WorkflowContractId] = '')");
            migrationBuilder.CreateIndex(name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "WorkflowId" });
            migrationBuilder.CreateIndex(name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "WorkflowId" });
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "WorkflowId" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256", "WorkflowContractId" }, onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "WorkflowId" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256", "WorkflowContractId" }, onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews");
            migrationBuilder.DropForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowDispositionReviews");
            migrationBuilder.DropIndex(name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews");
            migrationBuilder.DropIndex(name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256_WorkflowId", schema: "migration", table: "LegacyWorkflowDispositionReviews");
            migrationBuilder.DropCheckConstraint(name: "CK_LegacyXmlStaging_ContractAnchors", schema: "migration", table: "LegacyXmlStaging");
            migrationBuilder.DropUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256_WorkflowContractId", schema: "migration", table: "LegacyXmlStaging");
            migrationBuilder.DropColumn(name: "WorkflowContractId", schema: "migration", table: "LegacyXmlStaging");
            migrationBuilder.AddUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256_Kind", schema: "migration", table: "LegacyXmlStaging", columns: new[] { "Id", "ContentSha256", "Kind" });
            migrationBuilder.AddCheckConstraint(name: "CK_LegacyXmlStaging_TableContractAnchor", schema: "migration", table: "LegacyXmlStaging", sql: "([Kind] = 'Table' AND [TableContractId] = ISNULL([Identifier], '')) OR ([Kind] <> 'Table' AND [TableContractId] = '')");
            migrationBuilder.CreateIndex(name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "StagingKind" });
            migrationBuilder.CreateIndex(name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "StagingKind" });
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowActivityDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "StagingKind" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256", "Kind" }, onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind", schema: "migration", table: "LegacyWorkflowDispositionReviews", columns: new[] { "StagingId", "ContentSha256", "StagingKind" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256", "Kind" }, onDelete: ReferentialAction.Restrict);
        }
    }
}
