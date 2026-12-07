using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations;

/// <summary>Adds an explicit queue/challenge variant without touching existing games or ratings.</summary>
[DbContext(typeof(ChessDbContext))]
[Migration("20261109180000_AddGameVariantQueueAndChallenge")]
public partial class AddGameVariantQueueAndChallenge : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "Variant", schema: "game", table: "GameChallenges", type: "nvarchar(40)", maxLength: 40, nullable: false, defaultValue: "standard");
        migrationBuilder.AddColumn<string>(name: "Variant", schema: "game", table: "GameMatchmakingTickets", type: "nvarchar(40)", maxLength: 40, nullable: false, defaultValue: "standard");
        migrationBuilder.DropIndex(name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Status", schema: "game", table: "GameChallenges");
        migrationBuilder.DropIndex(name: "IX_GameMatchmakingTickets_TimeControl_Status_CreatedAtUtc", schema: "game", table: "GameMatchmakingTickets");
        migrationBuilder.CreateIndex(name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Variant_Status", schema: "game", table: "GameChallenges", columns: new[] { "ChallengerUserId", "OpponentUserId", "Variant", "Status" }, unique: true, filter: "[Status] = 'Pending'");
        migrationBuilder.CreateIndex(name: "IX_GameMatchmakingTickets_TimeControl_Variant_Status_CreatedAtUtc", schema: "game", table: "GameMatchmakingTickets", columns: new[] { "TimeControl", "Variant", "Status", "CreatedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Variant_Status", schema: "game", table: "GameChallenges");
        migrationBuilder.DropIndex(name: "IX_GameMatchmakingTickets_TimeControl_Variant_Status_CreatedAtUtc", schema: "game", table: "GameMatchmakingTickets");
        migrationBuilder.CreateIndex(name: "IX_GameChallenges_ChallengerUserId_OpponentUserId_Status", schema: "game", table: "GameChallenges", columns: new[] { "ChallengerUserId", "OpponentUserId", "Status" }, unique: true, filter: "[Status] = 'Pending'");
        migrationBuilder.CreateIndex(name: "IX_GameMatchmakingTickets_TimeControl_Status_CreatedAtUtc", schema: "game", table: "GameMatchmakingTickets", columns: new[] { "TimeControl", "Status", "CreatedAtUtc" });
        migrationBuilder.DropColumn(name: "Variant", schema: "game", table: "GameChallenges");
        migrationBuilder.DropColumn(name: "Variant", schema: "game", table: "GameMatchmakingTickets");
    }
}
