using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyXmlTableMappingReviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LegacyXmlTableMappingReviews",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StagingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TableId = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    MappingJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyXmlTableMappingReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId",
                        column: x => x.StagingId,
                        principalSchema: "migration",
                        principalTable: "LegacyXmlStaging",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlTableMappingReviews_ContentSha256_TableId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "ContentSha256", "TableId" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlTableMappingReviews_StagingId_CreatedAtUtc",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "StagingId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyXmlTableMappingReviews",
                schema: "migration");
        }
    }
}
