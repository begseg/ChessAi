using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeterministicWorkflowReviewOrdering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyWorkflowDispositionReviews_StagingId_WorkflowId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_WorkflowId_ActivityId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.CreateSequence(
                name: "LegacyWorkflowReviewOrder",
                schema: "migration");

            migrationBuilder.AddColumn<long>(
                name: "ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyWorkflowReviewOrder]");

            migrationBuilder.AddColumn<long>(
                name: "ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                type: "bigint",
                nullable: false,
                defaultValueSql: "NEXT VALUE FOR [migration].[LegacyWorkflowReviewOrder]");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowDispositionReviews_StagingId_WorkflowId_ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                columns: new[] { "StagingId", "WorkflowId", "ReviewOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_WorkflowId_ActivityId_ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                columns: new[] { "StagingId", "WorkflowId", "ActivityId", "ReviewOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LegacyWorkflowDispositionReviews_StagingId_WorkflowId_ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_WorkflowId_ActivityId_ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.DropColumn(
                name: "ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews");

            migrationBuilder.DropColumn(
                name: "ReviewOrder",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.DropSequence(
                name: "LegacyWorkflowReviewOrder",
                schema: "migration");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowDispositionReviews_StagingId_WorkflowId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                columns: new[] { "StagingId", "WorkflowId", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_WorkflowId_ActivityId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                columns: new[] { "StagingId", "WorkflowId", "ActivityId", "CreatedAtUtc" });
        }
    }
}
