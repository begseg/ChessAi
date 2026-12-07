using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStudyVariations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StudyVariations",
                schema: "study",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudyChapterId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentVariationId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Fen = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Pgn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Orientation = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudyVariations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StudyVariations_StudyChapters_StudyChapterId",
                        column: x => x.StudyChapterId,
                        principalSchema: "study",
                        principalTable: "StudyChapters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StudyVariations_StudyVariations_ParentVariationId",
                        column: x => x.ParentVariationId,
                        principalSchema: "study",
                        principalTable: "StudyVariations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StudyVariations_ParentVariationId",
                schema: "study",
                table: "StudyVariations",
                column: "ParentVariationId");

            migrationBuilder.CreateIndex(
                name: "IX_StudyVariations_StudyChapterId_ParentVariationId_SortOrder",
                schema: "study",
                table: "StudyVariations",
                columns: new[] { "StudyChapterId", "ParentVariationId", "SortOrder" },
                unique: true,
                filter: "[ParentVariationId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StudyVariations",
                schema: "study");
        }
    }
}
