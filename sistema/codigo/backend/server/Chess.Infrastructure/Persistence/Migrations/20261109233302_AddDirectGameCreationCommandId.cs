using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDirectGameCreationCommandId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CreationCommandId",
                schema: "game",
                table: "Games",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Games_WhitePlayerId_CreationCommandId",
                schema: "game",
                table: "Games",
                columns: new[] { "WhitePlayerId", "CreationCommandId" },
                unique: true,
                filter: "[CreationCommandId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Games_WhitePlayerId_CreationCommandId",
                schema: "game",
                table: "Games");

            migrationBuilder.DropColumn(
                name: "CreationCommandId",
                schema: "game",
                table: "Games");
        }
    }
}
