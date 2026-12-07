using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTrainingPuzzleAttemptCommandId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CommandId",
                schema: "training",
                table: "PuzzleAttempts",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_PuzzleAttempts_PuzzleId_UserId_CommandId",
                schema: "training",
                table: "PuzzleAttempts",
                columns: new[] { "PuzzleId", "UserId", "CommandId" },
                unique: true,
                filter: "[CommandId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_PuzzleAttempts_PuzzleId_UserId_CommandId",
                schema: "training",
                table: "PuzzleAttempts");

            migrationBuilder.DropColumn(
                name: "CommandId",
                schema: "training",
                table: "PuzzleAttempts");
        }
    }
}
