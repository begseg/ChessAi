using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyWorkflowActivityDispositionReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LegacyWorkflowActivityDispositionReviews",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StagingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    WorkflowId = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ActivityId = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ActivityName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ActivityType = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    RequiresManualReplacement = table.Column<bool>(type: "bit", nullable: false),
                    SuggestedDisposition = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DecisionOwner = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyWorkflowActivityDispositionReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId",
                        column: x => x.StagingId,
                        principalSchema: "migration",
                        principalTable: "LegacyXmlStaging",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyWorkflowActivityDispositionReviews_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_ContentSha256_WorkflowId_ActivityId",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                columns: new[] { "ContentSha256", "WorkflowId", "ActivityId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_ReviewedByUserId",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_WorkflowId_ActivityId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                columns: new[] { "StagingId", "WorkflowId", "ActivityId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyWorkflowActivityDispositionReviews",
                schema: "migration");
        }
    }
}
