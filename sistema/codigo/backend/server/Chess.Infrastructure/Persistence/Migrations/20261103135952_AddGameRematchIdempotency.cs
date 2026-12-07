using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGameRematchIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RematchOfGameId",
                schema: "game",
                table: "Games",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Games_RematchOfGameId",
                schema: "game",
                table: "Games",
                column: "RematchOfGameId",
                unique: true,
                filter: "[RematchOfGameId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Games_Games_RematchOfGameId",
                schema: "game",
                table: "Games",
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
                name: "FK_Games_Games_RematchOfGameId",
                schema: "game",
                table: "Games");

            migrationBuilder.DropIndex(
                name: "IX_Games_RematchOfGameId",
                schema: "game",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "RematchOfGameId",
                schema: "game",
                table: "Games");
        }
    }
}
