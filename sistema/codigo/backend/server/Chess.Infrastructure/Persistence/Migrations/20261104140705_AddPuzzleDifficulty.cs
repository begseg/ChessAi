using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPuzzleDifficulty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Mode",
                schema: "training",
                table: "Puzzles",
                type: "nvarchar(450)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)");

            migrationBuilder.AddColumn<string>(
                name: "Difficulty",
                schema: "training",
                table: "Puzzles",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Normal");

            migrationBuilder.CreateIndex(
                name: "IX_Puzzles_Mode_Difficulty",
                schema: "training",
                table: "Puzzles",
                columns: new[] { "Mode", "Difficulty" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Puzzles_Mode_Difficulty",
                schema: "training",
                table: "Puzzles");

            migrationBuilder.DropColumn(
                name: "Difficulty",
                schema: "training",
                table: "Puzzles");

            migrationBuilder.AlterColumn<string>(
                name: "Mode",
                schema: "training",
                table: "Puzzles",
                type: "nvarchar(max)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");
        }
    }
}
