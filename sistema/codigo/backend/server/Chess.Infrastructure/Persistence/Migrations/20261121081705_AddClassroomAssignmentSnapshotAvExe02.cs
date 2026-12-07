using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomAssignmentSnapshotAvExe02 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BoardFenSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "BoardPgnSelectedPathSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "BoardPgnSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "BoardRevisionSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "PuzzleCodeSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuzzleFenSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuzzleFinalMoveSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuzzleHintSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuzzleInitialMoveSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuzzleNameSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuzzlePgnSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PuzzleSolutionMovesSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Source",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BoardFenSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "BoardPgnSelectedPathSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "BoardPgnSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "BoardRevisionSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzleCodeSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzleFenSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzleFinalMoveSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzleHintSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzleInitialMoveSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzleNameSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzlePgnSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "PuzzleSolutionMovesSnapshot",
                schema: "classroom",
                table: "ClassroomAssignments");

            migrationBuilder.DropColumn(
                name: "Source",
                schema: "classroom",
                table: "ClassroomAssignments");
        }
    }
}
