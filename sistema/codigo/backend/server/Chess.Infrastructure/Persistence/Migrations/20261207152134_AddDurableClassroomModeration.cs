using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDurableClassroomModeration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "HandRaisedAtUtc",
                schema: "classroom",
                table: "ClassroomAttendances",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsMicrophoneActive",
                schema: "classroom",
                table: "ClassroomAttendances",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsMicrophoneAuthorized",
                schema: "classroom",
                table: "ClassroomAttendances",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ModerationUpdatedAtUtc",
                schema: "classroom",
                table: "ClassroomAttendances",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAttendances_ClassroomSessionId_HandRaisedAtUtc",
                schema: "classroom",
                table: "ClassroomAttendances",
                columns: new[] { "ClassroomSessionId", "HandRaisedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAttendances_ClassroomSessionId_IsMicrophoneAuthorized",
                schema: "classroom",
                table: "ClassroomAttendances",
                columns: new[] { "ClassroomSessionId", "IsMicrophoneAuthorized" },
                unique: true,
                filter: "[IsMicrophoneAuthorized] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassroomAttendances_ClassroomSessionId_HandRaisedAtUtc",
                schema: "classroom",
                table: "ClassroomAttendances");

            migrationBuilder.DropIndex(
                name: "IX_ClassroomAttendances_ClassroomSessionId_IsMicrophoneAuthorized",
                schema: "classroom",
                table: "ClassroomAttendances");

            migrationBuilder.DropColumn(
                name: "HandRaisedAtUtc",
                schema: "classroom",
                table: "ClassroomAttendances");

            migrationBuilder.DropColumn(
                name: "IsMicrophoneActive",
                schema: "classroom",
                table: "ClassroomAttendances");

            migrationBuilder.DropColumn(
                name: "IsMicrophoneAuthorized",
                schema: "classroom",
                table: "ClassroomAttendances");

            migrationBuilder.DropColumn(
                name: "ModerationUpdatedAtUtc",
                schema: "classroom",
                table: "ClassroomAttendances");
        }
    }
}
