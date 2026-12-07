using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentConfigurationProfileTorCfg : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TournamentConfigurationProfiles",
                schema: "competition",
                columns: table => new
                {
                    TournamentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TrainerUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EvaluationType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    InitialPositionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ManualDurationMinutes = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    ManualIncrement = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentConfigurationProfiles", x => x.TournamentId);
                    table.CheckConstraint("CK_TournamentConfigurationProfiles_EvaluationType", "[EvaluationType] IN ('Evaluated','NotEvaluated')");
                    table.CheckConstraint("CK_TournamentConfigurationProfiles_ManualTime", "[ManualDurationMinutes] > 0 AND [ManualDurationMinutes] <= 1440 AND [ManualIncrement] >= 0 AND [ManualIncrement] <= 600");
                    table.ForeignKey(
                        name: "FK_TournamentConfigurationProfiles_Positions_InitialPositionId",
                        column: x => x.InitialPositionId,
                        principalSchema: "gameconfig",
                        principalTable: "Positions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentConfigurationProfiles_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalSchema: "competition",
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TournamentConfigurationProfiles_Users_TrainerUserId",
                        column: x => x.TrainerUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentConfigurationProfiles_InitialPositionId",
                schema: "competition",
                table: "TournamentConfigurationProfiles",
                column: "InitialPositionId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentConfigurationProfiles_TrainerUserId",
                schema: "competition",
                table: "TournamentConfigurationProfiles",
                column: "TrainerUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TournamentConfigurationProfiles",
                schema: "competition");
        }
    }
}
