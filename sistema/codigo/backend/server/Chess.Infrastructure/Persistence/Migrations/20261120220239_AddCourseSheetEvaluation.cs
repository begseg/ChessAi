using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseSheetEvaluation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseSheetOptions",
                schema: "academy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseSheetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseSheetOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseSheetOptions_CourseSheets_CourseSheetId",
                        column: x => x.CourseSheetId,
                        principalSchema: "academy",
                        principalTable: "CourseSheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CourseSheetResults",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseSheetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    ElapsedSeconds = table.Column<int>(type: "int", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseSheetResults", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseSheetResults_CourseSheets_CourseSheetId",
                        column: x => x.CourseSheetId,
                        principalSchema: "academy",
                        principalTable: "CourseSheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseSheetResults_Users_StudentUserId",
                        column: x => x.StudentUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CourseSheetResponses",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseSheetResultId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseSheetOptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseSheetResponses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseSheetResponses_CourseSheetOptions_CourseSheetOptionId",
                        column: x => x.CourseSheetOptionId,
                        principalSchema: "academy",
                        principalTable: "CourseSheetOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseSheetResponses_CourseSheetResults_CourseSheetResultId",
                        column: x => x.CourseSheetResultId,
                        principalSchema: "learning",
                        principalTable: "CourseSheetResults",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetOptions_CourseSheetId_SortOrder",
                schema: "academy",
                table: "CourseSheetOptions",
                columns: new[] { "CourseSheetId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResponses_CourseSheetOptionId",
                schema: "learning",
                table: "CourseSheetResponses",
                column: "CourseSheetOptionId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResponses_CourseSheetResultId_CourseSheetOptionId",
                schema: "learning",
                table: "CourseSheetResponses",
                columns: new[] { "CourseSheetResultId", "CourseSheetOptionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_CourseSheetId_StudentUserId_SubmittedAtUtc",
                schema: "learning",
                table: "CourseSheetResults",
                columns: new[] { "CourseSheetId", "StudentUserId", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_StudentUserId",
                schema: "learning",
                table: "CourseSheetResults",
                column: "StudentUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseSheetResponses",
                schema: "learning");

            migrationBuilder.DropTable(
                name: "CourseSheetOptions",
                schema: "academy");

            migrationBuilder.DropTable(
                name: "CourseSheetResults",
                schema: "learning");
        }
    }
}
