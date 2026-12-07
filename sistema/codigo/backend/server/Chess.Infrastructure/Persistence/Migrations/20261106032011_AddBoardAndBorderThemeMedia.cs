using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBoardAndBorderThemeMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardBorderThemes",
                keyColumn: "Id",
                keyValue: new Guid("a3000000-0000-0000-0000-000000000002"),
                column: "ImagePath",
                value: "/assets/chess/borders/Forest/bg/forest1.png");

            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardBorderThemes",
                keyColumn: "Id",
                keyValue: new Guid("a3000000-0000-0000-0000-000000000003"),
                column: "ImagePath",
                value: "/assets/chess/borders/Ice/bg/ice1.png");

            migrationBuilder.InsertData(
                schema: "board",
                table: "BoardBorderThemes",
                columns: new[] { "Id", "Code", "ImagePath", "Name", "SortOrder", "Status" },
                values: new object[,]
                {
                    { new Guid("a3000000-0000-0000-0000-000000000004"), "DESERT", "/assets/chess/borders/Desert/bg/desert1.png", "Desierto", 4, "Active" },
                    { new Guid("a3000000-0000-0000-0000-000000000005"), "MOUNTAINS", "/assets/chess/borders/Mountains/Bg/BorderMountains.png", "Montañas", 5, "Active" }
                });

            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardThemes",
                keyColumn: "Id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000002"),
                column: "BackgroundImagePath",
                value: "/assets/chess/boards/Grass/Bg/GrassBoard.webp");

            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardThemes",
                keyColumn: "Id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000003"),
                column: "BackgroundImagePath",
                value: "/assets/chess/boards/Sand/Bg/SandBoard.jpg");

            migrationBuilder.InsertData(
                schema: "board",
                table: "BoardThemes",
                columns: new[] { "Id", "BackgroundImagePath", "Code", "DarkSquareColor", "Description", "LightSquareColor", "Name", "SortOrder", "Status" },
                values: new object[] { new Guid("a0000000-0000-0000-0000-000000000004"), "/assets/chess/boards/Snow/Bg/snow1.jpg", "SNOW", "#8ca4af", "Tema nieve", "#f2f6f8", "Nieve", 4, "Active" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "board",
                table: "BoardBorderThemes",
                keyColumn: "Id",
                keyValue: new Guid("a3000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "BoardBorderThemes",
                keyColumn: "Id",
                keyValue: new Guid("a3000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "BoardThemes",
                keyColumn: "Id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000004"));

            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardBorderThemes",
                keyColumn: "Id",
                keyValue: new Guid("a3000000-0000-0000-0000-000000000002"),
                column: "ImagePath",
                value: null);

            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardBorderThemes",
                keyColumn: "Id",
                keyValue: new Guid("a3000000-0000-0000-0000-000000000003"),
                column: "ImagePath",
                value: null);

            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardThemes",
                keyColumn: "Id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000002"),
                column: "BackgroundImagePath",
                value: null);

            migrationBuilder.UpdateData(
                schema: "board",
                table: "BoardThemes",
                keyColumn: "Id",
                keyValue: new Guid("a0000000-0000-0000-0000-000000000003"),
                column: "BackgroundImagePath",
                value: null);
        }
    }
}
