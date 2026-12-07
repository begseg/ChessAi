using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditableCountryImportBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LegacyCountryImportBatches",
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
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyCountryImportBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyCountryImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                        column: x => x.MappingReviewId,
                        principalSchema: "migration",
                        principalTable: "LegacyXmlTableMappingReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyCountryImportBatches_Users_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LegacyCountryImportRows",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Disposition = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TargetCountryId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyCountryImportRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyCountryImportRows_Countries_TargetCountryId",
                        column: x => x.TargetCountryId,
                        principalSchema: "reference",
                        principalTable: "Countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyCountryImportRows_LegacyCountryImportBatches_BatchId",
                        column: x => x.BatchId,
                        principalSchema: "migration",
                        principalTable: "LegacyCountryImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_MappingReviewId_ContentSha256",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                columns: new[] { "MappingReviewId", "ContentSha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_RequestedByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportRows_BatchId_SourceKey",
                schema: "migration",
                table: "LegacyCountryImportRows",
                columns: new[] { "BatchId", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportRows_TargetCountryId",
                schema: "migration",
                table: "LegacyCountryImportRows",
                column: "TargetCountryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyCountryImportRows",
                schema: "migration");

            migrationBuilder.DropTable(
                name: "LegacyCountryImportBatches",
                schema: "migration");
        }
    }
}
