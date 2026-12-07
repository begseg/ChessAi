using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyGuestRolesAndShareLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Role",
                schema: "study",
                table: "StudyGuests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Editor");

            migrationBuilder.CreateTable(
                name: "StudyShareLinks",
                schema: "study",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyShareLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyShareLinks_Studies_StudyId",
                        column: x => x.StudyId,
                        principalSchema: "study",
                        principalTable: "Studies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyShareLinks_StudyId_ExpiresAtUtc",
                schema: "study",
                table: "StudyShareLinks",
                columns: new[] { "StudyId", "ExpiresAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_StudyShareLinks_TokenHash",
                schema: "study",
                table: "StudyShareLinks",
                column: "TokenHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudyShareLinks",
                schema: "study");

            migrationBuilder.DropColumn(
                name: "Role",
                schema: "study",
                table: "StudyGuests");
        }
    }
}
