using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGameMatchmakingTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GameMatchmakingTickets",
                schema: "game",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TimeControl = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    GameId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ResolvedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameMatchmakingTickets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GameMatchmakingTickets_Games_GameId",
                        column: x => x.GameId,
                        principalSchema: "game",
                        principalTable: "Games",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_GameMatchmakingTickets_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_GameMatchmakingTickets_GameId",
                schema: "game",
                table: "GameMatchmakingTickets",
                column: "GameId");

            migrationBuilder.CreateIndex(
                name: "IX_GameMatchmakingTickets_TimeControl_Status_CreatedAtUtc",
                schema: "game",
                table: "GameMatchmakingTickets",
                columns: new[] { "TimeControl", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_GameMatchmakingTickets_UserId_Status",
                schema: "game",
                table: "GameMatchmakingTickets",
                columns: new[] { "UserId", "Status" },
                unique: true,
                filter: "[Status] = 'Queued'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GameMatchmakingTickets",
                schema: "game");
        }
    }
}
