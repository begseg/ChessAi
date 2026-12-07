using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAdministrativeChallengeCancellationTrace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdministrativeCancellationReason",
                schema: "game",
                table: "GameChallenges",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AdministrativelyCancelledByUserId",
                schema: "game",
                table: "GameChallenges",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_AdministrativelyCancelledByUserId",
                schema: "game",
                table: "GameChallenges",
                column: "AdministrativelyCancelledByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_GameChallenges_Users_AdministrativelyCancelledByUserId",
                schema: "game",
                table: "GameChallenges",
                column: "AdministrativelyCancelledByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GameChallenges_Users_AdministrativelyCancelledByUserId",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropIndex(
                name: "IX_GameChallenges_AdministrativelyCancelledByUserId",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropColumn(
                name: "AdministrativeCancellationReason",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropColumn(
                name: "AdministrativelyCancelledByUserId",
                schema: "game",
                table: "GameChallenges");
        }
    }
}
