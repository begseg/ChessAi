using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomBoardAnnotations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AnnotationRevision",
                schema: "classroom",
                table: "ClassroomSessions",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.CreateTable(
                name: "ClassroomBoardAnnotations",
                schema: "classroom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AuthorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    FromSquare = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    ToSquare = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                    Color = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomBoardAnnotations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassroomBoardAnnotations_ClassroomSessions_ClassroomSessionId",
                        column: x => x.ClassroomSessionId,
                        principalSchema: "classroom",
                        principalTable: "ClassroomSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassroomBoardAnnotations_Users_AuthorUserId",
                        column: x => x.AuthorUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomBoardAnnotations_AuthorUserId",
                schema: "classroom",
                table: "ClassroomBoardAnnotations",
                column: "AuthorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomBoardAnnotations_ClassroomSessionId_CreatedAtUtc",
                schema: "classroom",
                table: "ClassroomBoardAnnotations",
                columns: new[] { "ClassroomSessionId", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomBoardAnnotations",
                schema: "classroom");

            migrationBuilder.DropColumn(
                name: "AnnotationRevision",
                schema: "classroom",
                table: "ClassroomSessions");
        }
    }
}
