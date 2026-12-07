using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomPgnTreeSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClassroomSessions_PgnState",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.AddColumn<string>(
                name: "PgnSelectedPath",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE [classroom].[ClassroomSessions] " +
                "SET [PgnSelectedPath] = CASE WHEN [PgnMainlineMoveCount] = 1 THEN N'0' " +
                "ELSE REPLICATE(CAST(N'0/' AS nvarchar(max)), [PgnMainlineMoveCount] - 1) + N'0' END " +
                "WHERE [CurrentPgn] IS NOT NULL AND [PgnSelectedPath] IS NULL;");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClassroomSessions_PgnState",
                schema: "classroom",
                table: "ClassroomSessions",
                sql: "([CurrentPgn] IS NULL AND [PgnInitialFen] IS NULL AND [PgnSelectedPath] IS NULL AND [PgnMainlineMoveCount] = 0 AND [PgnVariationCount] = 0) OR ([CurrentPgn] IS NOT NULL AND [PgnInitialFen] IS NOT NULL AND [PgnSelectedPath] IS NOT NULL AND [PgnMainlineMoveCount] > 0 AND [PgnVariationCount] >= 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ClassroomSessions_PgnState",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "PgnSelectedPath",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ClassroomSessions_PgnState",
                schema: "classroom",
                table: "ClassroomSessions",
                sql: "([CurrentPgn] IS NULL AND [PgnInitialFen] IS NULL AND [PgnMainlineMoveCount] = 0 AND [PgnVariationCount] = 0) OR ([CurrentPgn] IS NOT NULL AND [PgnInitialFen] IS NOT NULL AND [PgnMainlineMoveCount] > 0 AND [PgnVariationCount] >= 0)");
        }
    }
}
