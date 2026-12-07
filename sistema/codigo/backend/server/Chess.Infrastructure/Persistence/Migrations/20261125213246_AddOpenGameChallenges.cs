using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOpenGameChallenges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Variant_Status",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.AlterColumn<Guid>(
                name: "OpponentUserId",
                schema: "game",
                table: "GameChallenges",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<int>(
                name: "MaximumRating",
                schema: "game",
                table: "GameChallenges",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumRating",
                schema: "game",
                table: "GameChallenges",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Variant_Status",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "ChallengerUserId", "OpponentUserId", "Variant", "Status" },
                unique: true,
                filter: "[OpponentUserId] IS NOT NULL AND [Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_ChallengerUserId_Status",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "ChallengerUserId", "Status" },
                unique: true,
                filter: "[OpponentUserId] IS NULL AND [Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_Status_Variant_TimeControl_CreatedAtUtc",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "Status", "Variant", "TimeControl", "CreatedAtUtc" },
                filter: "[OpponentUserId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Variant_Status",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropIndex(
                name: "IX_GameChallenges_ChallengerUserId_Status",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropIndex(
                name: "IX_GameChallenges_Status_Variant_TimeControl_CreatedAtUtc",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropColumn(
                name: "MaximumRating",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.DropColumn(
                name: "MinimumRating",
                schema: "game",
                table: "GameChallenges");

            migrationBuilder.AlterColumn<Guid>(
                name: "OpponentUserId",
                schema: "game",
                table: "GameChallenges",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Variant_Status",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "ChallengerUserId", "OpponentUserId", "Variant", "Status" },
                unique: true,
                filter: "[Status] = 'Pending'");
        }
    }
}
