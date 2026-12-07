using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportRestoreAuditActors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RestoredAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RestoredByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RestoredAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RestoredByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RestoredAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "RestoredByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_RestoredAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "RestoredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCourseImportBatches_RestoredByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "RestoredByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_RestoredAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "RestoredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyCountryImportBatches_RestoredByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "RestoredByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_RestoredAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "RestoredAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyAcademyImportBatches_RestoredByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "RestoredByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyAcademyImportBatches_Users_RestoredByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches",
                column: "RestoredByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCountryImportBatches_Users_RestoredByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches",
                column: "RestoredByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyCourseImportBatches_Users_RestoredByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches",
                column: "RestoredByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyAcademyImportBatches_Users_RestoredByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCountryImportBatches_Users_RestoredByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyCourseImportBatches_Users_RestoredByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_RestoredAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCourseImportBatches_RestoredByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_RestoredAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyCountryImportBatches_RestoredByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_RestoredAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropIndex(
                name: "IX_LegacyAcademyImportBatches_RestoredByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropColumn(
                name: "RestoredAtUtc",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropColumn(
                name: "RestoredByUserId",
                schema: "migration",
                table: "LegacyCourseImportBatches");

            migrationBuilder.DropColumn(
                name: "RestoredAtUtc",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "RestoredByUserId",
                schema: "migration",
                table: "LegacyCountryImportBatches");

            migrationBuilder.DropColumn(
                name: "RestoredAtUtc",
                schema: "migration",
                table: "LegacyAcademyImportBatches");

            migrationBuilder.DropColumn(
                name: "RestoredByUserId",
                schema: "migration",
                table: "LegacyAcademyImportBatches");
        }
    }
}
