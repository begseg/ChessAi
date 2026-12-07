using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCoordinatedRematchRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RematchOfGameId",
                schema: "game",
                table: "GameChallenges",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_RematchOfGameId_Status",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "RematchOfGameId", "Status" },
                unique: true,
                filter: "[RematchOfGameId] IS NOT NULL AND [Status] = 'Pending'");

            migrationBuilder.AddForeignKey(
                name: "FK_GameChallenges_Games_RematchOfGameId",
                schema: "game",
                table: "GameChallenges",
                column: "RematchOfGameId",
                principalSchema: "game",
                principalTable: "Games",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GameChallenges_Games_RematchOfGameId",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropIndex(
                name: "IX_GameChallenges_RematchOfGameId_Status",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropColumn(
                name: "RematchOfGameId",
                schema: "game",
                table: "GameChallenges");
        }
    }
}
