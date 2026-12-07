using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddGlickoRatingAuditSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ExpectedScore",
                schema: "competition",
                table: "RatingChanges",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NewDeviation",
                schema: "competition",
                table: "RatingChanges",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "NewVolatility",
                schema: "competition",
                table: "RatingChanges",
                type: "decimal(12,8)",
                precision: 12,
                scale: 8,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "OpponentPreviousDeviation",
                schema: "competition",
                table: "RatingChanges",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "OpponentPreviousRating",
                schema: "competition",
                table: "RatingChanges",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "PreviousDeviation",
                schema: "competition",
                table: "RatingChanges",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "PreviousVolatility",
                schema: "competition",
                table: "RatingChanges",
                type: "decimal(12,8)",
                precision: 12,
                scale: 8,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "RatingContext",
                schema: "competition",
                table: "RatingChanges",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "RatingDeviation",
                schema: "competition",
                table: "PlayerRatings",
                type: "decimal(9,6)",
                precision: 9,
                scale: 6,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Volatility",
                schema: "competition",
                table: "PlayerRatings",
                type: "decimal(12,8)",
                precision: 12,
                scale: 8,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExpectedScore",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "NewDeviation",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "NewVolatility",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "OpponentPreviousDeviation",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "OpponentPreviousRating",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "PreviousDeviation",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "PreviousVolatility",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "RatingContext",
                schema: "competition",
                table: "RatingChanges");

            migrationBuilder.DropColumn(
                name: "RatingDeviation",
                schema: "competition",
                table: "PlayerRatings");

            migrationBuilder.DropColumn(
                name: "Volatility",
                schema: "competition",
                table: "PlayerRatings");
        }
    }
}
