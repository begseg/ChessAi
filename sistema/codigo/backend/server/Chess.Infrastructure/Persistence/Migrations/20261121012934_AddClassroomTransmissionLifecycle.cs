using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomTransmissionLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsTransmissionActive",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "TransmissionEndedAtUtc",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "TransmissionStartedAtUtc",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsTransmissionActive",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "TransmissionEndedAtUtc",
                schema: "classroom",
                table: "ClassroomSessions");

            migrationBuilder.DropColumn(
                name: "TransmissionStartedAtUtc",
                schema: "classroom",
                table: "ClassroomSessions");
        }
    }
}
