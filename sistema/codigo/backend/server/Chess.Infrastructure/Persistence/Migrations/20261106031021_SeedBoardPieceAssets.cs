using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedBoardPieceAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "board",
                table: "PieceAssets",
                columns: new[] { "Id", "Color", "ImagePath", "Piece", "PieceVariantId" },
                values: new object[,]
                {
                    { new Guid("a4000000-0000-0000-0000-000100000001"), "White", "/assets/chess/pieces/classic2/white/Pawn/Pawn.png", "Pawn", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000100000002"), "White", "/assets/chess/pieces/classic2/white/Knight/Knight.png", "Knight", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000100000003"), "White", "/assets/chess/pieces/classic2/white/Bishop/Bishop.png", "Bishop", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000100000004"), "White", "/assets/chess/pieces/classic2/white/Rook/Rook.png", "Rook", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000100000005"), "White", "/assets/chess/pieces/classic2/white/Queen/Queen.png", "Queen", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000100000006"), "White", "/assets/chess/pieces/classic2/white/King/King.png", "King", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000200000001"), "Black", "/assets/chess/pieces/classic2/black/Pawn/Pawn.png", "Pawn", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000200000002"), "Black", "/assets/chess/pieces/classic2/black/Knight/Knight.png", "Knight", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000200000003"), "Black", "/assets/chess/pieces/classic2/black/Bishop/Bishop.png", "Bishop", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000200000004"), "Black", "/assets/chess/pieces/classic2/black/Rook/Rook.png", "Rook", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000200000005"), "Black", "/assets/chess/pieces/classic2/black/Queen/Queen.png", "Queen", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a4000000-0000-0000-0000-000200000006"), "Black", "/assets/chess/pieces/classic2/black/King/King.png", "King", new Guid("a2000000-0000-0000-0000-000000000002") },
                    { new Guid("a5000000-0000-0000-0000-000100000001"), "White", "/assets/chess/pieces/classic3/white/Pawn/Pawn.png", "Pawn", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000100000002"), "White", "/assets/chess/pieces/classic3/white/Knight/Knight.png", "Knight", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000100000003"), "White", "/assets/chess/pieces/classic3/white/Bishop/Bishop.png", "Bishop", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000100000004"), "White", "/assets/chess/pieces/classic3/white/Rook/Rook.png", "Rook", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000100000005"), "White", "/assets/chess/pieces/classic3/white/Queen/Queen.png", "Queen", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000100000006"), "White", "/assets/chess/pieces/classic3/white/King/King.png", "King", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000200000001"), "Black", "/assets/chess/pieces/classic3/black/Pawn/Pawn.png", "Pawn", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000200000002"), "Black", "/assets/chess/pieces/classic3/black/Knight/Knight.png", "Knight", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000200000003"), "Black", "/assets/chess/pieces/classic3/black/Bishop/Bishop.png", "Bishop", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000200000004"), "Black", "/assets/chess/pieces/classic3/black/Rook/Rook.png", "Rook", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000200000005"), "Black", "/assets/chess/pieces/classic3/black/Queen/Queen.png", "Queen", new Guid("a2000000-0000-0000-0000-000000000003") },
                    { new Guid("a5000000-0000-0000-0000-000200000006"), "Black", "/assets/chess/pieces/classic3/black/King/King.png", "King", new Guid("a2000000-0000-0000-0000-000000000003") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000100000001"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000100000002"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000100000003"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000100000004"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000100000005"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000100000006"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000200000001"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000200000002"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000200000003"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000200000004"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000200000005"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a4000000-0000-0000-0000-000200000006"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000100000001"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000100000002"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000100000003"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000100000004"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000100000005"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000100000006"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000200000001"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000200000002"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000200000003"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000200000004"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000200000005"));

            migrationBuilder.DeleteData(
                schema: "board",
                table: "PieceAssets",
                keyColumn: "Id",
                keyValue: new Guid("a5000000-0000-0000-0000-000200000006"));
        }
    }
}
