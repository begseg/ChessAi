using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddArenaLobbyState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ActiveArenaGameId",
                schema: "competition",
                table: "TournamentParticipants",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ArenaLobbyHeartbeatAtUtc",
                schema: "competition",
                table: "TournamentParticipants",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsInArenaLobby",
                schema: "competition",
                table: "TournamentParticipants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentParticipants_ActiveArenaGameId",
                schema: "competition",
                table: "TournamentParticipants",
                column: "ActiveArenaGameId",
                filter: "[ActiveArenaGameId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentParticipants_TournamentId_IsInArenaLobby_ArenaLobbyHeartbeatAtUtc",
                schema: "competition",
                table: "TournamentParticipants",
                columns: new[] { "TournamentId", "IsInArenaLobby", "ArenaLobbyHeartbeatAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentParticipants_UserId",
                schema: "competition",
                table: "TournamentParticipants",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentParticipants_Games_ActiveArenaGameId",
                schema: "competition",
                table: "TournamentParticipants",
                column: "ActiveArenaGameId",
                principalSchema: "game",
                principalTable: "Games",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentParticipants_Tournaments_TournamentId",
                schema: "competition",
                table: "TournamentParticipants",
                column: "TournamentId",
                principalSchema: "competition",
                principalTable: "Tournaments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_TournamentParticipants_Users_UserId",
                schema: "competition",
                table: "TournamentParticipants",
                column: "UserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TournamentParticipants_Games_ActiveArenaGameId",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropForeignKey(
                name: "FK_TournamentParticipants_Tournaments_TournamentId",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropForeignKey(
                name: "FK_TournamentParticipants_Users_UserId",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropIndex(
                name: "IX_TournamentParticipants_ActiveArenaGameId",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropIndex(
                name: "IX_TournamentParticipants_TournamentId_IsInArenaLobby_ArenaLobbyHeartbeatAtUtc",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropIndex(
                name: "IX_TournamentParticipants_UserId",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropColumn(
                name: "ActiveArenaGameId",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropColumn(
                name: "ArenaLobbyHeartbeatAtUtc",
                schema: "competition",
                table: "TournamentParticipants");

            migrationBuilder.DropColumn(
                name: "IsInArenaLobby",
                schema: "competition",
                table: "TournamentParticipants");
        }
    }
}
