using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBattleRushCommandId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CommandId",
                schema: "training",
                table: "BattleRushes",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushes_ChallengerUserId_CommandId",
                schema: "training",
                table: "BattleRushes",
                columns: new[] { "ChallengerUserId", "CommandId" },
                unique: true,
                filter: "[CommandId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_BattleRushes_ChallengerUserId_CommandId",
                schema: "training",
                table: "BattleRushes");

            migrationBuilder.DropColumn(
                name: "CommandId",
                schema: "training",
                table: "BattleRushes");
        }
    }
}
