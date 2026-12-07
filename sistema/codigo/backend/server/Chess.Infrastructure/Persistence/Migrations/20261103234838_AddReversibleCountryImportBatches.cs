using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReversibleCountryImportBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RevertedAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RevertedByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_RevertedAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "RevertedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_RevertedByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "RevertedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCountryImportBatches_Users_RevertedByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "RevertedByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCountryImportBatches_Users_RevertedByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_RevertedAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_RevertedByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "RevertedAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "RevertedByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches");
        }
    }
}
