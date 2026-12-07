using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleCourseSheetEvaluationSubmissionAvEvl01 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseSheetResults_CourseSheetId_StudentUserId_SubmittedAtUtc",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_CourseSheetId_StudentUserId",
                schema: "learning",
                table: "CourseSheetResults",
                columns: new[] { "CourseSheetId", "StudentUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseSheetResults_CourseSheetId_StudentUserId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_CourseSheetId_StudentUserId_SubmittedAtUtc",
                schema: "learning",
                table: "CourseSheetResults",
                columns: new[] { "CourseSheetId", "StudentUserId", "SubmittedAtUtc" });
        }
    }
}
