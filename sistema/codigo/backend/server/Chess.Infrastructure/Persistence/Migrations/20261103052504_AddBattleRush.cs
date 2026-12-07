using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBattleRush : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BattleRushConfigurations",
                schema: "training",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    TargetExercises = table.Column<int>(type: "int", nullable: false),
                    MaximumErrors = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattleRushConfigurations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BattleRushes",
                schema: "training",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChallengerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpponentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Difficulty = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Origin = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    TargetExercises = table.Column<int>(type: "int", nullable: false),
                    MaximumErrors = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    EndsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    WinnerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ChallengerCorrectAnswers = table.Column<int>(type: "int", nullable: false),
                    OpponentCorrectAnswers = table.Column<int>(type: "int", nullable: false),
                    ChallengerErrors = table.Column<int>(type: "int", nullable: false),
                    OpponentErrors = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattleRushes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BattleRushes_Users_ChallengerUserId",
                        column: x => x.ChallengerUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BattleRushes_Users_OpponentUserId",
                        column: x => x.OpponentUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BattleRushAttempts",
                schema: "training",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BattleRushId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PuzzleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattleRushAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BattleRushAttempts_BattleRushes_BattleRushId",
                        column: x => x.BattleRushId,
                        principalSchema: "training",
                        principalTable: "BattleRushes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BattleRushAttempts_Puzzles_PuzzleId",
                        column: x => x.PuzzleId,
                        principalSchema: "training",
                        principalTable: "Puzzles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BattleRushAttempts_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "BattleRushPuzzles",
                schema: "training",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BattleRushId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PuzzleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BattleRushPuzzles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BattleRushPuzzles_BattleRushes_BattleRushId",
                        column: x => x.BattleRushId,
                        principalSchema: "training",
                        principalTable: "BattleRushes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BattleRushPuzzles_Puzzles_PuzzleId",
                        column: x => x.PuzzleId,
                        principalSchema: "training",
                        principalTable: "Puzzles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushAttempts_BattleRushId_SubmittedAtUtc",
                schema: "training",
                table: "BattleRushAttempts",
                columns: new[] { "BattleRushId", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushAttempts_BattleRushId_UserId_PuzzleId",
                schema: "training",
                table: "BattleRushAttempts",
                columns: new[] { "BattleRushId", "UserId", "PuzzleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushAttempts_PuzzleId",
                schema: "training",
                table: "BattleRushAttempts",
                column: "PuzzleId");

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushAttempts_UserId",
                schema: "training",
                table: "BattleRushAttempts",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushConfigurations_IsActive",
                schema: "training",
                table: "BattleRushConfigurations",
                column: "IsActive",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushes_ChallengerUserId_Status_CreatedAtUtc",
                schema: "training",
                table: "BattleRushes",
                columns: new[] { "ChallengerUserId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushes_OpponentUserId_Status_CreatedAtUtc",
                schema: "training",
                table: "BattleRushes",
                columns: new[] { "OpponentUserId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushPuzzles_BattleRushId_PuzzleId",
                schema: "training",
                table: "BattleRushPuzzles",
                columns: new[] { "BattleRushId", "PuzzleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushPuzzles_BattleRushId_SortOrder",
                schema: "training",
                table: "BattleRushPuzzles",
                columns: new[] { "BattleRushId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BattleRushPuzzles_PuzzleId",
                schema: "training",
                table: "BattleRushPuzzles",
                column: "PuzzleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BattleRushAttempts",
                schema: "training");

            migrationBuilder.DropTable(
                name: "BattleRushConfigurations",
                schema: "training");

            migrationBuilder.DropTable(
                name: "BattleRushPuzzles",
                schema: "training");

            migrationBuilder.DropTable(
                name: "BattleRushes",
                schema: "training");
        }
    }
}
