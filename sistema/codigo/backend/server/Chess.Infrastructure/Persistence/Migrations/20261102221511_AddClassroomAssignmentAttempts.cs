using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomAssignmentAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomAssignmentAttempts",
                schema: "classroom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AttemptNumber = table.Column<int>(type: "int", nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    SubmittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomAssignmentAttempts", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignmentAttempts_ClassroomAssignmentId_StudentUserId",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts",
                columns: new[] { "ClassroomAssignmentId", "StudentUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignmentAttempts_ClassroomAssignmentId_StudentUserId_AttemptNumber",
                schema: "classroom",
                table: "ClassroomAssignmentAttempts",
                columns: new[] { "ClassroomAssignmentId", "StudentUserId", "AttemptNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomAssignmentAttempts",
                schema: "classroom");
        }
    }
}
