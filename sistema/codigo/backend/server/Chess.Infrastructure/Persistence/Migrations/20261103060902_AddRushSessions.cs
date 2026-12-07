using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRushSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RushSessions",
                schema: "training",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Difficulty = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false),
                    TargetExercises = table.Column<int>(type: "int", nullable: false),
                    MaximumErrors = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndsAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CorrectAnswers = table.Column<int>(type: "int", nullable: false),
                    Errors = table.Column<int>(type: "int", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RushSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RushSessions_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RushAttempts",
                schema: "training",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RushSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PuzzleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RushAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RushAttempts_Puzzles_PuzzleId",
                        column: x => x.PuzzleId,
                        principalSchema: "training",
                        principalTable: "Puzzles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RushAttempts_RushSessions_RushSessionId",
                        column: x => x.RushSessionId,
                        principalSchema: "training",
                        principalTable: "RushSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RushPuzzles",
                schema: "training",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RushSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PuzzleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RushPuzzles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RushPuzzles_Puzzles_PuzzleId",
                        column: x => x.PuzzleId,
                        principalSchema: "training",
                        principalTable: "Puzzles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RushPuzzles_RushSessions_RushSessionId",
                        column: x => x.RushSessionId,
                        principalSchema: "training",
                        principalTable: "RushSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RushAttempts_PuzzleId",
                schema: "training",
                table: "RushAttempts",
                column: "PuzzleId");

            migrationBuilder.CreateIndex(
                name: "IX_RushAttempts_RushSessionId_PuzzleId",
                schema: "training",
                table: "RushAttempts",
                columns: new[] { "RushSessionId", "PuzzleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RushPuzzles_PuzzleId",
                schema: "training",
                table: "RushPuzzles",
                column: "PuzzleId");

            migrationBuilder.CreateIndex(
                name: "IX_RushPuzzles_RushSessionId_PuzzleId",
                schema: "training",
                table: "RushPuzzles",
                columns: new[] { "RushSessionId", "PuzzleId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RushPuzzles_RushSessionId_SortOrder",
                schema: "training",
                table: "RushPuzzles",
                columns: new[] { "RushSessionId", "SortOrder" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RushSessions_UserId_Status_CreatedAtUtc",
                schema: "training",
                table: "RushSessions",
                columns: new[] { "UserId", "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RushAttempts",
                schema: "training");

            migrationBuilder.DropTable(
                name: "RushPuzzles",
                schema: "training");

            migrationBuilder.DropTable(
                name: "RushSessions",
                schema: "training");
        }
    }
}
