using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixActiveGameParticipantGameIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ActiveGameParticipants_GameId",
                schema: "game",
                table: "ActiveGameParticipants");

            migrationBuilder.CreateIndex(
                name: "IX_ActiveGameParticipants_GameId",
                schema: "game",
                table: "ActiveGameParticipants",
                column: "GameId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ActiveGameParticipants_GameId",
                schema: "game",
                table: "ActiveGameParticipants");

            migrationBuilder.CreateIndex(
                name: "IX_ActiveGameParticipants_GameId",
                schema: "game",
                table: "ActiveGameParticipants",
                column: "GameId",
                unique: true);
        }
    }
}
