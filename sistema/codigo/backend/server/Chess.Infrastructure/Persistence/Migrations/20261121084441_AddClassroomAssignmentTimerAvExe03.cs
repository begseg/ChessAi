using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomAssignmentTimerAvExe03 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurationMinutes",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "StartsAtUtc",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClassroomAssignments_Schedule",
                schema: "classroom",
                table: "ClassroomAssignments",
                sql: "([DurationMinutes] = 0 AND [StartsAtUtc] IS NULL) OR ([DurationMinutes] BETWEEN 1 AND 1440 AND [StartsAtUtc] IS NOT NULL AND [DueAtUtc] = DATEADD(minute, [DurationMinutes], [StartsAtUtc]))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClassroomAssignments_Schedule",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "DurationMinutes",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "StartsAtUtc",
                schema: "classroom",
                table: "ClassroomAssignments");
        }
    }
}
