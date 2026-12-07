using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlignLegacyRatingDefaultsTorRat : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [competition].[PlayerRatings]
                SET [Rating] = 1500
                WHERE [Rating] = 1200 AND [GamesPlayed] = 0;

                UPDATE [competition].[PlayerRatingContexts]
                SET [Rating] = 1500
                WHERE [Rating] = 1200 AND [GamesPlayed] = 0;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentional no-op: reverting every untouched 1500 record to 1200
            // would corrupt users whose legitimate legacy starting value was 1500.
            // Roll forward with a targeted audited correction if this normalization
            // ever needs to be changed.
        }
    }
}
