using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImportLegacyBoardAppearanceCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CssFilter",
                schema: "board",
                table: "PieceVariants",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "LightSquareColor",
                schema: "board",
                table: "BoardThemes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(7)",
                oldMaxLength: 7);

            migrationBuilder.AlterColumn<string>(
                name: "DarkSquareColor",
                schema: "board",
                table: "BoardThemes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(7)",
                oldMaxLength: 7);

            migrationBuilder.UpdateData(
                schema: "board",
                table: "PieceVariants",
                keyColumn: "Id",
                keyValue: new Guid("a2000000-0000-0000-0000-000000000001"),
                column: "CssFilter",
                value: "");

            migrationBuilder.Sql(ReadImportSql());

            migrationBuilder.UpdateData(
                schema: "board",
                table: "PieceVariants",
                keyColumn: "Id",
                keyValue: new Guid("a2000000-0000-0000-0000-000000000002"),
                column: "CssFilter",
                value: "");

            migrationBuilder.UpdateData(
                schema: "board",
                table: "PieceVariants",
                keyColumn: "Id",
                keyValue: new Guid("a2000000-0000-0000-0000-000000000003"),
                column: "CssFilter",
                value: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CssFilter",
                schema: "board",
                table: "PieceVariants");

            migrationBuilder.AlterColumn<string>(
                name: "LightSquareColor",
                schema: "board",
                table: "BoardThemes",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "DarkSquareColor",
                schema: "board",
                table: "BoardThemes",
                type: "nvarchar(7)",
                maxLength: 7,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(20)",
                oldMaxLength: 20);
        }

        private static string ReadImportSql()
        {
            const string resourceName = "Chess.Infrastructure.Persistence.Migrations.BoardAppearanceLegacyImport.sql";
            using var stream = typeof(ImportLegacyBoardAppearanceCatalog).Assembly.GetManifestResourceStream(resourceName)
                ?? throw new InvalidOperationException($"Embedded migration resource '{resourceName}' was not found.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
