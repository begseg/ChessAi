using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOfferingClassroomMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ClassroomAvailableFromUtc",
                schema: "academy",
                table: "CourseOfferings",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ClassroomMode",
                schema: "academy",
                table: "CourseOfferings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Scheduled");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClassroomAvailableFromUtc",
                schema: "academy",
                table: "CourseOfferings");

            migrationBuilder.DropColumn(
                name: "ClassroomMode",
                schema: "academy",
                table: "CourseOfferings");
        }
    }
}
