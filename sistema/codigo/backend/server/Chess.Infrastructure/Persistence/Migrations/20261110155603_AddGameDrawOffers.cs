using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGameDrawOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DrawOfferByPlayerId",
                schema: "game",
                table: "Games",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DrawOfferCreatedAtUtc",
                schema: "game",
                table: "Games",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Games_DrawOfferByPlayerId",
                schema: "game",
                table: "Games",
                column: "DrawOfferByPlayerId",
                filter: "[DrawOfferByPlayerId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Games_DrawOfferByPlayerId",
                schema: "game",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "DrawOfferByPlayerId",
                schema: "game",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "DrawOfferCreatedAtUtc",
                schema: "game",
                table: "Games");
        }
    }
}
