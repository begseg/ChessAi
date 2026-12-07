using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddBoardAppearanceCatalogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "board");

            migrationBuilder.AddColumn<bool>(
                name: "AutoQueenPromotion",
                schema: "identity",
                table: "UserPreferences",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "BoardBorderThemeId",
                schema: "identity",
                table: "UserPreferences",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BoardCoordinates",
                schema: "identity",
                table: "UserPreferences",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Outer");

            migrationBuilder.AddColumn<Guid>(
                name: "BoardThemeId",
                schema: "identity",
                table: "UserPreferences",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PieceCollectionId",
                schema: "identity",
                table: "UserPreferences",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PieceSize",
                schema: "identity",
                table: "UserPreferences",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 1m);

            migrationBuilder.AddColumn<Guid>(
                name: "PieceVariantId",
                schema: "identity",
                table: "UserPreferences",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "ShowOpponentConfiguration",
                schema: "identity",
                table: "UserPreferences",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "BoardBorderThemes",
                schema: "board",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ImagePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoardBorderThemes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BoardThemes",
                schema: "board",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    BackgroundImagePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LightSquareColor = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    DarkSquareColor = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BoardThemes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PieceCollections",
                schema: "board",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PieceCollections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PieceVariants",
                schema: "board",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PieceCollectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PieceVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PieceVariants_PieceCollections_PieceCollectionId",
                        column: x => x.PieceCollectionId,
                        principalSchema: "board",
                        principalTable: "PieceCollections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PieceAssets",
                schema: "board",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PieceVariantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Color = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Piece = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ImagePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PieceAssets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PieceAssets_PieceVariants_PieceVariantId",
                        column: x => x.PieceVariantId,
                        principalSchema: "board",
                        principalTable: "PieceVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "board",
                table: "BoardBorderThemes",
                columns: new[] { "Id", "Code", "ImagePath", "Name", "SortOrder", "Status" },
                values: new object[,]
                {
                    { new Guid("a3000000-0000-0000-0000-000000000001"), "NONE", null, "Sin borde", 1, "Active" },
                    { new Guid("a3000000-0000-0000-0000-000000000002"), "FOREST", null, "Bosque", 2, "Active" },
                    { new Guid("a3000000-0000-0000-0000-000000000003"), "ICE", null, "Hielo", 3, "Active" }
                });

            migrationBuilder.InsertData(
                schema: "board",
                table: "BoardThemes",
                columns: new[] { "Id", "BackgroundImagePath", "Code", "DarkSquareColor", "Description", "LightSquareColor", "Name", "SortOrder", "Status" },
                values: new object[,]
                {
                    { new Guid("a0000000-0000-0000-0000-000000000001"), null, "CLASSIC", "#b58863", "Tablero estándar", "#f0d9b5", "Clásico", 1, "Active" },
                    { new Guid("a0000000-0000-0000-0000-000000000002"), null, "GRASS", "#769656", "Tema verde", "#eeeed2", "Césped", 2, "Active" },
                    { new Guid("a0000000-0000-0000-0000-000000000003"), null, "SAND", "#c99b68", "Tema arena", "#f0d9b5", "Arena", 3, "Active" }
                });

            migrationBuilder.InsertData(
                schema: "board",
                table: "PieceCollections",
                columns: new[] { "Id", "Code", "Description", "Name", "SortOrder", "Status" },
                values: new object[] { new Guid("a1000000-0000-0000-0000-000000000001"), "STANDARD", "Colección inicial de ChessFace", "Piezas estándar", 1, "Active" });

            migrationBuilder.InsertData(
                schema: "board",
                table: "PieceVariants",
                columns: new[] { "Id", "Code", "Description", "Name", "PieceCollectionId", "SortOrder", "Status" },
                values: new object[,]
                {
                    { new Guid("a2000000-0000-0000-0000-000000000001"), "CLASSIC", "Piezas estándar", "Clásicas", new Guid("a1000000-0000-0000-0000-000000000001"), 1, "Active" },
                    { new Guid("a2000000-0000-0000-0000-000000000002"), "CLASSIC2", "Variante clásica", "Clásicas 2", new Guid("a1000000-0000-0000-0000-000000000001"), 2, "Active" },
                    { new Guid("a2000000-0000-0000-0000-000000000003"), "CLASSIC3", "Variante clásica", "Clásicas 3", new Guid("a1000000-0000-0000-0000-000000000001"), 3, "Active" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserPreferences_BoardThemeId",
                schema: "identity",
                table: "UserPreferences",
                column: "BoardThemeId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPreferences_PieceCollectionId",
                schema: "identity",
                table: "UserPreferences",
                column: "PieceCollectionId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPreferences_PieceVariantId",
                schema: "identity",
                table: "UserPreferences",
                column: "PieceVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_BoardBorderThemes_Code",
                schema: "board",
                table: "BoardBorderThemes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BoardBorderThemes_Status_SortOrder",
                schema: "board",
                table: "BoardBorderThemes",
                columns: new[] { "Status", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_BoardThemes_Code",
                schema: "board",
                table: "BoardThemes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BoardThemes_Status_SortOrder",
                schema: "board",
                table: "BoardThemes",
                columns: new[] { "Status", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_PieceAssets_PieceVariantId_Color_Piece",
                schema: "board",
                table: "PieceAssets",
                columns: new[] { "PieceVariantId", "Color", "Piece" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PieceCollections_Code",
                schema: "board",
                table: "PieceCollections",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PieceCollections_Status_SortOrder",
                schema: "board",
                table: "PieceCollections",
                columns: new[] { "Status", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_PieceVariants_PieceCollectionId_Code",
                schema: "board",
                table: "PieceVariants",
                columns: new[] { "PieceCollectionId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PieceVariants_PieceCollectionId_Status_SortOrder",
                schema: "board",
                table: "PieceVariants",
                columns: new[] { "PieceCollectionId", "Status", "SortOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BoardBorderThemes",
                schema: "board");

            migrationBuilder.DropTable(
                name: "BoardThemes",
                schema: "board");

            migrationBuilder.DropTable(
                name: "PieceAssets",
                schema: "board");

            migrationBuilder.DropTable(
                name: "PieceVariants",
                schema: "board");

            migrationBuilder.DropTable(
                name: "PieceCollections",
                schema: "board");

            migrationBuilder.DropIndex(
                name: "IX_UserPreferences_BoardThemeId",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropIndex(
                name: "IX_UserPreferences_PieceCollectionId",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropIndex(
                name: "IX_UserPreferences_PieceVariantId",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "AutoQueenPromotion",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "BoardBorderThemeId",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "BoardCoordinates",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "BoardThemeId",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "PieceCollectionId",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "PieceSize",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "PieceVariantId",
                schema: "identity",
                table: "UserPreferences");

            migrationBuilder.DropColumn(
                name: "ShowOpponentConfiguration",
                schema: "identity",
                table: "UserPreferences");
        }
    }
}
