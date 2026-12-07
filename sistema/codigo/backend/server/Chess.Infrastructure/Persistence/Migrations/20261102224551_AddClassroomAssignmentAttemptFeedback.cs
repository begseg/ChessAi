using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomAssignmentAttemptFeedback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "FeedbackTeacherUserId",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FeedbackUpdatedAtUtc",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TeacherFeedback",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignmentAttempts_FeedbackTeacherUserId",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts",
                column: "FeedbackTeacherUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassroomAssignmentAttempts_FeedbackTeacherUserId",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts");

            migrationBuilder.DropColumn(
                name: "FeedbackTeacherUserId",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts");

            migrationBuilder.DropColumn(
                name: "FeedbackUpdatedAtUtc",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts");

            migrationBuilder.DropColumn(
                name: "TeacherFeedback",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts");
        }
    }
}
