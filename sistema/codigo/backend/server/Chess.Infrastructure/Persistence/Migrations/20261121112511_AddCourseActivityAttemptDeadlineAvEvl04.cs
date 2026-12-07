using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseActivityAttemptDeadlineAvEvl04 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ExpiresAtUtc",
                schema: "learning",
                table: "CourseActivityAttempts",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CourseActivityAttempts_Deadline",
                schema: "learning",
                table: "CourseActivityAttempts",
                sql: "[ExpiresAtUtc] IS NULL OR [StartedAtUtc] IS NULL OR [ExpiresAtUtc] > [StartedAtUtc]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CourseActivityAttempts_Deadline",
                schema: "learning",
                table: "CourseActivityAttempts");

            migrationBuilder.DropColumn(
                name: "ExpiresAtUtc",
                schema: "learning",
                table: "CourseActivityAttempts");
        }
    }
}
