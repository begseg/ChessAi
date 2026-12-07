using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomBoardLastMove : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LastMoveFrom",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LastMoveTo",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "nvarchar(2)",
                maxLength: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastMoveFrom",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "LastMoveTo",
                schema: "classroom",
                table: "ClassroomSessions");
        }
    }
}
