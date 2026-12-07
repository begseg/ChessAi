using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentChatTorCht : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TournamentChatMessages",
                schema: "competition",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TournamentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CommandId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Text = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SentAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TournamentChatMessages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TournamentChatMessages_Tournaments_TournamentId",
                        column: x => x.TournamentId,
                        principalSchema: "competition",
                        principalTable: "Tournaments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentChatMessages_Users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TournamentChatMessages_Users_DeletedByUserId",
                        column: x => x.DeletedByUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TournamentChatMessages_AuthorUserId",
                schema: "competition",
                table: "TournamentChatMessages",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentChatMessages_DeletedByUserId",
                schema: "competition",
                table: "TournamentChatMessages",
                column: "DeletedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_TournamentChatMessages_TournamentId_AuthorUserId_CommandId",
                schema: "competition",
                table: "TournamentChatMessages",
                columns: new[] { "TournamentId", "AuthorUserId", "CommandId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TournamentChatMessages_TournamentId_SentAtUtc_Id",
                schema: "competition",
                table: "TournamentChatMessages",
                columns: new[] { "TournamentId", "SentAtUtc", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TournamentChatMessages",
                schema: "competition");
        }
    }
}
