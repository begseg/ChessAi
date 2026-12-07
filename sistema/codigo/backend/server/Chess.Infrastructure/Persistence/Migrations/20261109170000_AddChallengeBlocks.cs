using System;
using Chess.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ChessDbContext))]
[Migration("20261109170000_AddChallengeBlocks")]
public partial class AddChallengeBlocks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "UserChallengeBlocks",
            schema: "identity",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                BlockedUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserChallengeBlocks", x => x.Id);
                table.ForeignKey("FK_UserChallengeBlocks_Users_BlockedUserId", x => x.BlockedUserId, principalSchema: "identity", principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_UserChallengeBlocks_Users_UserId", x => x.UserId, principalSchema: "identity", principalTable: "Users", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex(name: "IX_UserChallengeBlocks_UserId_BlockedUserId", schema: "identity", table: "UserChallengeBlocks", columns: new[] { "UserId", "BlockedUserId" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_UserChallengeBlocks_UserId_CreatedAtUtc", schema: "identity", table: "UserChallengeBlocks", columns: new[] { "UserId", "CreatedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "UserChallengeBlocks", schema: "identity");
}
