using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGameConfigurationCatalogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "gameconfig");

            migrationBuilder.CreateTable(
                name: "Modes",
                schema: "gameconfig",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Modes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Positions",
                schema: "gameconfig",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Positions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Variants",
                schema: "gameconfig",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Variants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TimeControls",
                schema: "gameconfig",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ModeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InitialMinutes = table.Column<int>(type: "int", nullable: false),
                    IncrementSeconds = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TimeControls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TimeControls_Modes_ModeId",
                        column: x => x.ModeId,
                        principalSchema: "gameconfig",
                        principalTable: "Modes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            // Legacy operational catalog, normalized only for codes that have a
            // supported server rules implementation. FENPosicion itself contains
            // labels Top/Bottom, not a FEN payload.
            var seededAt = new DateTimeOffset(2026, 11, 11, 0, 0, 0, TimeSpan.Zero);
            var bullet = new Guid("c1000000-0000-0000-0000-000000000001");
            var blitz = new Guid("c1000000-0000-0000-0000-000000000002");
            var rapid = new Guid("c1000000-0000-0000-0000-000000000003");
            var correspondence = new Guid("c1000000-0000-0000-0000-000000000004");
            migrationBuilder.InsertData(table: "Modes", schema: "gameconfig", columns: new[] { "Id", "Code", "Name", "Description", "Status", "CreatedAtUtc", "UpdatedAtUtc" }, values: new object[,]
            {
                { bullet, "bullet", "Bala", "Modalidad de partidas rápidas.", "Active", seededAt, seededAt },
                { blitz, "blitz", "Blitz", "Modalidad blitz.", "Active", seededAt, seededAt },
                { rapid, "rapid", "Rápida", "Modalidad rápida.", "Active", seededAt, seededAt },
                { correspondence, "correspondence", "Por correspondencia", "Catálogo legacy inactivo.", "Archived", seededAt, seededAt }
            });
            migrationBuilder.InsertData(table: "Positions", schema: "gameconfig", columns: new[] { "Id", "Code", "Name", "Description", "Status", "CreatedAtUtc", "UpdatedAtUtc" }, values: new object[,]
            {
                { new Guid("c2000000-0000-0000-0000-000000000001"), "top", "Top", "Opción legacy de posición para torneo; no contiene FEN.", "Active", seededAt, seededAt },
                { new Guid("c2000000-0000-0000-0000-000000000002"), "bottom", "Bottom", "Opción legacy de posición para torneo; no contiene FEN.", "Active", seededAt, seededAt }
            });
            migrationBuilder.InsertData(table: "Variants", schema: "gameconfig", columns: new[] { "Id", "Code", "Name", "Description", "Status", "CreatedAtUtc", "UpdatedAtUtc" }, values: new object[,]
            {
                { new Guid("c3000000-0000-0000-0000-000000000001"), "standard", "Estándar", "Ajedrez clásico.", "Active", seededAt, seededAt },
                { new Guid("c3000000-0000-0000-0000-000000000002"), "kingofthehill", "Rey de la colina", "Gana quien lleva su rey al centro.", "Active", seededAt, seededAt },
                { new Guid("c3000000-0000-0000-0000-000000000003"), "chess960", "Ajedrez 960", "Posición Fischer Random.", "Active", seededAt, seededAt },
                { new Guid("c3000000-0000-0000-0000-000000000004"), "threecheck", "3 Jaques", "Gana quien da tres jaques.", "Active", seededAt, seededAt },
                { new Guid("c3000000-0000-0000-0000-000000000005"), "handicap", "Posición personalizada / Hándicap", "Partida desde FEN validado.", "Active", seededAt, seededAt },
                { new Guid("c3000000-0000-0000-0000-000000000006"), "blind", "Ajedrez ciego", "Notación privada durante la partida.", "Active", seededAt, seededAt },
                { new Guid("c3000000-0000-0000-0000-000000000007"), "ghost", "Ajedrez fantasma", "Notación privada durante la partida.", "Active", seededAt, seededAt },
                { new Guid("c3000000-0000-0000-0000-000000000008"), "crazyhouse", "Crazyhouse", "Inactiva: requiere reservas y drops.", "Archived", seededAt, seededAt }
            });
            migrationBuilder.InsertData(table: "TimeControls", schema: "gameconfig", columns: new[] { "Id", "ModeId", "InitialMinutes", "IncrementSeconds", "Status", "CreatedAtUtc", "UpdatedAtUtc" }, values: new object[,]
            {
                { new Guid("c4000000-0000-0000-0000-000000000001"), bullet, 1, 0, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000002"), bullet, 1, 1, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000003"), blitz, 3, 0, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000004"), blitz, 3, 2, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000005"), blitz, 5, 0, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000006"), blitz, 5, 5, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000007"), rapid, 10, 0, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000008"), rapid, 15, 10, "Active", seededAt, seededAt },
                { new Guid("c4000000-0000-0000-0000-000000000009"), rapid, 30, 0, "Active", seededAt, seededAt }
            });

            migrationBuilder.CreateIndex(
                name: "IX_Modes_Code",
                schema: "gameconfig",
                table: "Modes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Positions_Code",
                schema: "gameconfig",
                table: "Positions",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TimeControls_ModeId_InitialMinutes_IncrementSeconds",
                schema: "gameconfig",
                table: "TimeControls",
                columns: new[] { "ModeId", "InitialMinutes", "IncrementSeconds" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Variants_Code",
                schema: "gameconfig",
                table: "Variants",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Positions",
                schema: "gameconfig");

            migrationBuilder.DropTable(
                name: "TimeControls",
                schema: "gameconfig");

            migrationBuilder.DropTable(
                name: "Variants",
                schema: "gameconfig");

            migrationBuilder.DropTable(
                name: "Modes",
                schema: "gameconfig");
        }
    }
}
