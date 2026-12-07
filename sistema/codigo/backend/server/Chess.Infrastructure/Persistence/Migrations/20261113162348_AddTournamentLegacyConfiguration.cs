using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentLegacyConfiguration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaximumStreak",
                schema: "competition",
                table: "Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.AddColumn<int>(
                name: "MinimumGames",
                schema: "competition",
                table: "Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<int>(
                name: "MinimumStreak",
                schema: "competition",
                table: "Tournaments",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "StreakIncrement",
                schema: "competition",
                table: "Tournaments",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: false,
                defaultValue: 0.5m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaximumStreak",
                schema: "competition",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "MinimumGames",
                schema: "competition",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "MinimumStreak",
                schema: "competition",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "StreakIncrement",
                schema: "competition",
                table: "Tournaments");
        }
    }
}
