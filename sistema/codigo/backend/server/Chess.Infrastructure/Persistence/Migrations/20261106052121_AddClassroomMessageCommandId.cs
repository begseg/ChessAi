using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomMessageCommandId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CommandId",
                schema: "classroom",
                table: "ClassroomMessages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomMessages_ClassroomSessionId_SenderUserId_CommandId",
                schema: "classroom",
                table: "ClassroomMessages",
                columns: new[] { "ClassroomSessionId", "SenderUserId", "CommandId" },
                unique: true,
                filter: "[CommandId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassroomMessages_ClassroomSessionId_SenderUserId_CommandId",
                schema: "classroom",
                table: "ClassroomMessages");

            migrationBuilder.DropColumn(
                name: "CommandId",
                schema: "classroom",
                table: "ClassroomMessages");
        }
    }
}
