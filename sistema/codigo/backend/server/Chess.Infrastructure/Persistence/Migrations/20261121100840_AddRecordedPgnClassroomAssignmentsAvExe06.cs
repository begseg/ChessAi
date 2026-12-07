using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecordedPgnClassroomAssignmentsAvExe06 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassroomAssignments_ClassroomSessionId_PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.AlterColumn<Guid>(
                name: "PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignments_ClassroomSessionId_PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments",
                columns: new[] { "ClassroomSessionId", "PuzzleId" },
                unique: true,
                filter: "[PuzzleId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassroomAssignments_ClassroomSessionId_PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.AlterColumn<Guid>(
                name: "PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignments_ClassroomSessionId_PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments",
                columns: new[] { "ClassroomSessionId", "PuzzleId" },
                unique: true);
        }
    }
}
