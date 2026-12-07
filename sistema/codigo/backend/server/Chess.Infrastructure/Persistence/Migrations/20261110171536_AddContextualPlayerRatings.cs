using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddContextualPlayerRatings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlayerRatingContexts",
                schema: "competition",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TypeCode = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    Rating = table.Column<int>(type: "int", nullable: false),
                    RatingDeviation = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Volatility = table.Column<decimal>(type: "decimal(12,8)", precision: 12, scale: 8, nullable: false),
                    GamesPlayed = table.Column<int>(type: "int", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerRatingContexts", x => new { x.UserId, x.TypeCode });
                    table.ForeignKey(
                        name: "FK_PlayerRatingContexts_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerRatingContexts_TypeCode_Rating_GamesPlayed",
                schema: "competition",
                table: "PlayerRatingContexts",
                columns: new[] { "TypeCode", "Rating", "GamesPlayed" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerRatingContexts",
                schema: "competition");
        }
    }
}
