using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomBoardControllersAvBrd13 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BlackControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "WhiteControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomSessions_BlackControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions",
                column: "BlackControllerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomSessions_WhiteControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions",
                column: "WhiteControllerUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassroomSessions_Users_BlackControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions",
                column: "BlackControllerUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ClassroomSessions_Users_WhiteControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions",
                column: "WhiteControllerUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassroomSessions_Users_BlackControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropForeignKey(
                name: "FK_ClassroomSessions_Users_WhiteControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropIndex(
                name: "IX_ClassroomSessions_BlackControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropIndex(
                name: "IX_ClassroomSessions_WhiteControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "BlackControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "WhiteControllerUserId",
                schema: "classroom",
                table: "ClassroomSessions");
        }
    }
}
