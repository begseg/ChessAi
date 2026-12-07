using System;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ChessDbContext))]
[Migration("20261111180000_AddAcademyTournamentAssignmentsAca08")]
public partial class AddAcademyTournamentAssignmentsAca08 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AcademyTournamentAssignments",
            schema: "academy",
            columns: table => new
            {
                AcademyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TournamentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AcademyTournamentAssignments", x => new { x.AcademyId, x.TournamentId });
                table.ForeignKey("FK_AcademyTournamentAssignments_Academies_AcademyId", x => x.AcademyId, principalTable: "Academies", principalColumn: "Id", onDelete: ReferentialAction.Restrict, principalSchema: "academy");
                table.ForeignKey("FK_AcademyTournamentAssignments_Tournaments_TournamentId", x => x.TournamentId, principalTable: "Tournaments", principalColumn: "Id", onDelete: ReferentialAction.Restrict, principalSchema: "competition");
            });
        migrationBuilder.CreateIndex(name: "IX_AcademyTournamentAssignments_TournamentId", schema: "academy", table: "AcademyTournamentAssignments", column: "TournamentId", unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "AcademyTournamentAssignments", schema: "academy");
}
