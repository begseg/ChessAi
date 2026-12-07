using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueClassroomAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignments_ClassroomSessionId_PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments",
                columns: new[] { "ClassroomSessionId", "PuzzleId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassroomAssignments_ClassroomSessionId_PuzzleId",
                schema: "classroom",
                table: "ClassroomAssignments");
        }
    }
}
