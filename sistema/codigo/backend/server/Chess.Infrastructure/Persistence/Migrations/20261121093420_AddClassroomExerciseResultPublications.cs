using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomExerciseResultPublications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomExerciseResultPublications",
                schema: "classroom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublishedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ResultsJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomExerciseResultPublications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassroomExerciseResultPublications_ClassroomSessions_ClassroomSessionId",
                        column: x => x.ClassroomSessionId,
                        principalSchema: "classroom",
                        principalTable: "ClassroomSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomExerciseResultPublications_ClassroomSessionId_PublishedAtUtc",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications",
                columns: new[] { "ClassroomSessionId", "PublishedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomExerciseResultPublications",
                schema: "classroom");
        }
    }
}
