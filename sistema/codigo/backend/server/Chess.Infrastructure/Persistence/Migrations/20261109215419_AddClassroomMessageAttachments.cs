using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomMessageAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AttachmentContentType",
                schema: "classroom",
                table: "ClassroomMessages",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentFileName",
                schema: "classroom",
                table: "ClassroomMessages",
                type: "nvarchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AttachmentKey",
                schema: "classroom",
                table: "ClassroomMessages",
                type: "nvarchar(240)",
                maxLength: 240,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AttachmentContentType",
                schema: "classroom",
                table: "ClassroomMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentFileName",
                schema: "classroom",
                table: "ClassroomMessages");

            migrationBuilder.DropColumn(
                name: "AttachmentKey",
                schema: "classroom",
                table: "ClassroomMessages");
        }
    }
}
