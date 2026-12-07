using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditableCourseImportBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LegacyCourseImportBatches",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MappingReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceLabel = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ContentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TotalRows = table.Column<int>(type: "int", nullable: false),
                    ImportedRows = table.Column<int>(type: "int", nullable: false),
                    SkippedRows = table.Column<int>(type: "int", nullable: false),
                    QuarantinedRows = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RevertedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RevertedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyCourseImportBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyCourseImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                        column: x => x.MappingReviewId,
                        principalSchema: "migration",
                        principalTable: "LegacyXmlTableMappingReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyCourseImportBatches_Users_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyCourseImportBatches_Users_RevertedByUserId",
                        column: x => x.RevertedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LegacyCourseImportRows",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Disposition = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TargetCourseId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyCourseImportRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyCourseImportRows_Courses_TargetCourseId",
                        column: x => x.TargetCourseId,
                        principalSchema: "academy",
                        principalTable: "Courses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyCourseImportRows_LegacyCourseImportBatches_BatchId",
                        column: x => x.BatchId,
                        principalSchema: "migration",
                        principalTable: "LegacyCourseImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_MappingReviewId_ContentSha256",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                columns: new[] { "MappingReviewId", "ContentSha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_RequestedByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_RevertedAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "RevertedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_RevertedByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "RevertedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportRows_BatchId_SourceKey",
                schema: "migration",
                table: "LegacyCourseImportRows",
                columns: new[] { "BatchId", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportRows_TargetCourseId",
                schema: "migration",
                table: "LegacyCourseImportRows",
                column: "TargetCourseId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyCourseImportRows",
                schema: "migration");

            migrationBuilder.DropTable(
                name: "LegacyCourseImportBatches",
                schema: "migration");
        }
    }
}
