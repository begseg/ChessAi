using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActiveGameAvailabilityIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Games_BlackPlayerId",
                schema: "game",
                table: "Games");

            migrationBuilder.DropIndex(
                name: "IX_Games_WhitePlayerId",
                schema: "game",
                table: "Games");

            migrationBuilder.CreateIndex(
                name: "IX_Games_BlackPlayerId",
                schema: "game",
                table: "Games",
                column: "BlackPlayerId",
                filter: "[Status] = 'Active'");

            migrationBuilder.CreateIndex(
                name: "IX_Games_WhitePlayerId",
                schema: "game",
                table: "Games",
                column: "WhitePlayerId",
                filter: "[Status] = 'Active'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Games_BlackPlayerId",
                schema: "game",
                table: "Games");

            migrationBuilder.DropIndex(
                name: "IX_Games_WhitePlayerId",
                schema: "game",
                table: "Games");

            migrationBuilder.CreateIndex(
                name: "IX_Games_BlackPlayerId",
                schema: "game",
                table: "Games",
                column: "BlackPlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_Games_WhitePlayerId",
                schema: "game",
                table: "Games",
                column: "WhitePlayerId");
        }
    }
}
