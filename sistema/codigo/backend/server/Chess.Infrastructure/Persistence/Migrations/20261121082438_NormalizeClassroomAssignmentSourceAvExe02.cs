using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeClassroomAssignmentSourceAvExe02 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [classroom].[ClassroomAssignments] SET [Source] = N'preloaded' WHERE [Source] = N'';");

            migrationBuilder.AlterColumn<string>(
                name: "Source",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "preloaded",
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Source",
                schema: "classroom",
                table: "ClassroomAssignments",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(40)",
                oldMaxLength: 40,
                oldDefaultValue: "preloaded");
        }
    }
}
