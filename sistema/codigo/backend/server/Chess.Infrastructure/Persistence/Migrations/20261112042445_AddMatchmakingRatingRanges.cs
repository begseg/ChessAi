using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchmakingRatingRanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaximumRating",
                schema: "game",
                table: "GameMatchmakingTickets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MinimumRating",
                schema: "game",
                table: "GameMatchmakingTickets",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaximumRating",
                schema: "game",
                table: "GameMatchmakingTickets");

            migrationBuilder.DropColumn(
                name: "MinimumRating",
                schema: "game",
                table: "GameMatchmakingTickets");
        }
    }
}
