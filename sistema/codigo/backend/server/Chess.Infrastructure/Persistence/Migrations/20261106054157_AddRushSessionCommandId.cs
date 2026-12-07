using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRushSessionCommandId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CommandId",
                schema: "training",
                table: "RushSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RushSessions_UserId_CommandId",
                schema: "training",
                table: "RushSessions",
                columns: new[] { "UserId", "CommandId" },
                unique: true,
                filter: "[CommandId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RushSessions_UserId_CommandId",
                schema: "training",
                table: "RushSessions");

            migrationBuilder.DropColumn(
                name: "CommandId",
                schema: "training",
                table: "RushSessions");
        }
    }
}
