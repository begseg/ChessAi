using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseHomeworkSubmissionsAvEvl05 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttachmentContentType",
                schema: "academy",
                table: "CourseSheets",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentFileName",
                schema: "academy",
                table: "CourseSheets",
                type: "nvarchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "AttachmentSize",
                schema: "academy",
                table: "CourseSheets",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CourseHomeworkSubmissions",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseSheetId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileKey = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Score = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    Feedback = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseHomeworkSubmissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseHomeworkSubmissions_CourseSheets_CourseSheetId",
                        column: x => x.CourseSheetId,
                        principalSchema: "academy",
                        principalTable: "CourseSheets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseHomeworkSubmissions_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalSchema: "academy",
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CourseHomeworkSubmissions_Users_ReviewedByUserId",
                        column: x => x.ReviewedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseHomeworkSubmissions_CourseSheetId",
                schema: "learning",
                table: "CourseHomeworkSubmissions",
                column: "CourseSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseHomeworkSubmissions_EnrollmentId_CourseSheetId",
                schema: "learning",
                table: "CourseHomeworkSubmissions",
                columns: new[] { "EnrollmentId", "CourseSheetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseHomeworkSubmissions_ReviewedByUserId",
                schema: "learning",
                table: "CourseHomeworkSubmissions",
                column: "ReviewedByUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseHomeworkSubmissions",
                schema: "learning");

            migrationBuilder.DropColumn(
                name: "AttachmentContentType",
                schema: "academy",
                table: "CourseSheets");

            migrationBuilder.DropColumn(
                name: "AttachmentFileName",
                schema: "academy",
                table: "CourseSheets");

            migrationBuilder.DropColumn(
                name: "AttachmentSize",
                schema: "academy",
                table: "CourseSheets");
        }
    }
}
