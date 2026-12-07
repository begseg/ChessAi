using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomBoardPgn : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrentPgn",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PgnInitialFen",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PgnMainlineMoveCount",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PgnVariationCount",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClassroomSessions_PgnState",
                schema: "classroom",
                table: "ClassroomSessions",
                sql: "([CurrentPgn] IS NULL AND [PgnInitialFen] IS NULL AND [PgnMainlineMoveCount] = 0 AND [PgnVariationCount] = 0) OR ([CurrentPgn] IS NOT NULL AND [PgnInitialFen] IS NOT NULL AND [PgnMainlineMoveCount] > 0 AND [PgnVariationCount] >= 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClassroomSessions_PgnState",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "CurrentPgn",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "PgnInitialFen",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "PgnMainlineMoveCount",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "PgnVariationCount",
                schema: "classroom",
                table: "ClassroomSessions");
        }
    }
}
