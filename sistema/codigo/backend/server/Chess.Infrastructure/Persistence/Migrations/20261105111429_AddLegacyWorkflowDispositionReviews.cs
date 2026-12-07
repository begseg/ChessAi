using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyWorkflowDispositionReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LegacyWorkflowDispositionReviews",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StagingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    WorkflowId = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    SuggestedDisposition = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SuggestedModernOperation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SuggestedModernRoute = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RequiresManualReplacement = table.Column<bool>(type: "bit", nullable: false),
                    DeclaredActivityCount = table.Column<int>(type: "int", nullable: false),
                    DecisionOwner = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyWorkflowDispositionReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId",
                        column: x => x.StagingId,
                        principalSchema: "migration",
                        principalTable: "LegacyXmlStaging",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyWorkflowDispositionReviews_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowDispositionReviews_ContentSha256_WorkflowId",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                columns: new[] { "ContentSha256", "WorkflowId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowDispositionReviews_ReviewedByUserId",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                column: "ReviewedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowDispositionReviews_StagingId_WorkflowId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                columns: new[] { "StagingId", "WorkflowId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyWorkflowDispositionReviews",
                schema: "migration");
        }
    }
}
