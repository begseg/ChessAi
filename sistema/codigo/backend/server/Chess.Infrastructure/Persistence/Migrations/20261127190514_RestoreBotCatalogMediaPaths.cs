using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RestoreBotCatalogMediaPaths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [bot].[BotCategories]
                SET [ImageUrl] = CONCAT('/uploads/bots/categories/', TRY_CONVERT(int, [Code]), '.png')
                WHERE [Code] IN ('0001', '0002', '0003', '0004')
                  AND NULLIF(LTRIM(RTRIM([ImageUrl])), '') IS NULL;

                UPDATE [bot].[BotProfiles]
                SET [ImageUrl] = CONCAT('/uploads/bots/profiles/', TRY_CONVERT(int, RIGHT([Code], 4)), '.png')
                WHERE [Code] IN (
                    'LEG-BOT-0013', 'LEG-BOT-0014', 'LEG-BOT-0015', 'LEG-BOT-0016',
                    'LEG-BOT-0017', 'LEG-BOT-0018', 'LEG-BOT-0019', 'LEG-BOT-0020',
                    'LEG-BOT-0021', 'LEG-BOT-0022', 'LEG-BOT-0023', 'LEG-BOT-0024')
                  AND NULLIF(LTRIM(RTRIM([ImageUrl])), '') IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [bot].[BotCategories]
                SET [ImageUrl] = NULL
                WHERE [Code] IN ('0001', '0002', '0003', '0004')
                  AND [ImageUrl] = CONCAT('/uploads/bots/categories/', TRY_CONVERT(int, [Code]), '.png');

                UPDATE [bot].[BotProfiles]
                SET [ImageUrl] = NULL
                WHERE [Code] IN (
                    'LEG-BOT-0013', 'LEG-BOT-0014', 'LEG-BOT-0015', 'LEG-BOT-0016',
                    'LEG-BOT-0017', 'LEG-BOT-0018', 'LEG-BOT-0019', 'LEG-BOT-0020',
                    'LEG-BOT-0021', 'LEG-BOT-0022', 'LEG-BOT-0023', 'LEG-BOT-0024')
                  AND [ImageUrl] = CONCAT('/uploads/bots/profiles/', TRY_CONVERT(int, RIGHT([Code], 4)), '.png');
                """);
        }
    }
}
