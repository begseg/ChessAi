using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentRounds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TournamentRounds",
                schema: "competition",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Number = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TournamentRounds_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalSchema: "competition",
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TournamentPairings",
                schema: "competition",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TournamentRoundId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    WhiteUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BlackUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GameId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Result = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    WhiteScore = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    BlackScore = table.Column<decimal>(type: "decimal(4,2)", precision: 4, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentPairings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TournamentPairings_Games_GameId",
                        column: x => x.GameId,
                        principalSchema: "game",
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentPairings_TournamentRounds_TournamentRoundId",
                        column: x => x.TournamentRoundId,
                        principalSchema: "competition",
                        principalTable: "TournamentRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentPairings_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalSchema: "competition",
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentPairings_Users_BlackUserId",
                        column: x => x.BlackUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentPairings_Users_WhiteUserId",
                        column: x => x.WhiteUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentPairings_BlackUserId",
                schema: "competition",
                table: "TournamentPairings",
                column: "BlackUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentPairings_GameId",
                schema: "competition",
                table: "TournamentPairings",
                column: "GameId",
                unique: true,
                filter: "[GameId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentPairings_TournamentId",
                schema: "competition",
                table: "TournamentPairings",
                column: "TournamentId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentPairings_TournamentRoundId_WhiteUserId",
                schema: "competition",
                table: "TournamentPairings",
                columns: new[] { "TournamentRoundId", "WhiteUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentPairings_WhiteUserId",
                schema: "competition",
                table: "TournamentPairings",
                column: "WhiteUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentRounds_TournamentId_Number",
                schema: "competition",
                table: "TournamentRounds",
                columns: new[] { "TournamentId", "Number" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TournamentPairings",
                schema: "competition");

            migrationBuilder.DropTable(
                name: "TournamentRounds",
                schema: "competition");
        }
    }
}
