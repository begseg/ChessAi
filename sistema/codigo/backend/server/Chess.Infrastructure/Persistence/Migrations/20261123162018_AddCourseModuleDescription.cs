using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ChessDbContext))]
[Migration("20261123162018_AddCourseModuleDescription")]
public partial class AddCourseModuleDescription : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.AddColumn<string>(
        name: "Description",
        schema: "academy",
        table: "CourseModules",
        type: "nvarchar(2000)",
        maxLength: 2000,
        nullable: false,
        defaultValue: "");

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropColumn(
        name: "Description",
        schema: "academy",
        table: "CourseModules");
}
