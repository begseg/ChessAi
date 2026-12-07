using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGameChallenges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GameChallenges",
                schema: "game",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChallengerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpponentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimeControl = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GameId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RespondedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameChallenges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameChallenges_Games_GameId",
                        column: x => x.GameId,
                        principalSchema: "game",
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GameChallenges_Users_ChallengerUserId",
                        column: x => x.ChallengerUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GameChallenges_Users_OpponentUserId",
                        column: x => x.OpponentUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Status",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "ChallengerUserId", "OpponentUserId", "Status" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_ChallengerUserId_Status_CreatedAtUtc",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "ChallengerUserId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_GameId",
                schema: "game",
                table: "GameChallenges",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_GameChallenges_OpponentUserId_Status_CreatedAtUtc",
                schema: "game",
                table: "GameChallenges",
                columns: new[] { "OpponentUserId", "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GameChallenges",
                schema: "game");
        }
    }
}
