using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyXmlStaging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "migration");

            migrationBuilder.CreateTable(
                name: "LegacyXmlStaging",
                schema: "migration",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UploadedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OriginLabel = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Identifier = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    ContentSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    SanitizedXml = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QuarantineReasons = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsQuarantined = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegacyXmlStaging", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlStaging_ContentSha256_OriginLabel",
                schema: "migration",
                table: "LegacyXmlStaging",
                columns: new[] { "ContentSha256", "OriginLabel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlStaging_CreatedAtUtc",
                schema: "migration",
                table: "LegacyXmlStaging",
                column: "CreatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LegacyXmlStaging",
                schema: "migration");
        }
    }
}
