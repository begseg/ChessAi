using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAuditableAcademyImportBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LegacyAcademyImportBatches",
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
                    table.PrimaryKey("PK_LegacyAcademyImportBatches", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyAcademyImportBatches_LegacyXmlTableMappingReviews_MappingReviewId",
                        column: x => x.MappingReviewId,
                        principalSchema: "migration",
                        principalTable: "LegacyXmlTableMappingReviews",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyAcademyImportBatches_Users_RequestedByUserId",
                        column: x => x.RequestedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyAcademyImportBatches_Users_RevertedByUserId",
                        column: x => x.RevertedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LegacyAcademyImportRows",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SourceKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Disposition = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TargetAcademyId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyAcademyImportRows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyAcademyImportRows_Academies_TargetAcademyId",
                        column: x => x.TargetAcademyId,
                        principalSchema: "academy",
                        principalTable: "Academies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_LegacyAcademyImportRows_LegacyAcademyImportBatches_BatchId",
                        column: x => x.BatchId,
                        principalSchema: "migration",
                        principalTable: "LegacyAcademyImportBatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_CreatedAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_MappingReviewId_ContentSha256",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                columns: new[] { "MappingReviewId", "ContentSha256" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_RequestedByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "RequestedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_RevertedAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "RevertedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_RevertedByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "RevertedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportRows_BatchId_SourceKey",
                schema: "migration",
                table: "LegacyAcademyImportRows",
                columns: new[] { "BatchId", "SourceKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportRows_TargetAcademyId",
                schema: "migration",
                table: "LegacyAcademyImportRows",
                column: "TargetAcademyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyAcademyImportRows",
                schema: "migration");

            migrationBuilder.DropTable(
                name: "LegacyAcademyImportBatches",
                schema: "migration");
        }
    }
}
