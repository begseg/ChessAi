using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomAssignmentAttemptRubricScores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomAssignmentAttemptRubricScores",
                schema: "classroom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomAssignmentAttemptId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomAssignmentRubricCriterionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Score = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Feedback = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    TeacherUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomAssignmentAttemptRubricScores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassroomAssignmentAttemptRubricScores_ClassroomAssignmentAttempts_ClassroomAssignmentAttemptId",
                        column: x => x.ClassroomAssignmentAttemptId,
                        principalSchema: "classroom",
                        principalTable: "ClassroomAssignmentAttempts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ClassroomAssignmentAttemptRubricScores_ClassroomAssignmentRubricCriteria_ClassroomAssignmentRubricCriterionId",
                        column: x => x.ClassroomAssignmentRubricCriterionId,
                        principalSchema: "classroom",
                        principalTable: "ClassroomAssignmentRubricCriteria",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignmentAttemptRubricScores_ClassroomAssignmentAttemptId_ClassroomAssignmentRubricCriterionId",
                schema: "classroom",
                table: "ClassroomAssignmentAttemptRubricScores",
                columns: new[] { "ClassroomAssignmentAttemptId", "ClassroomAssignmentRubricCriterionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignmentAttemptRubricScores_ClassroomAssignmentRubricCriterionId",
                schema: "classroom",
                table: "ClassroomAssignmentAttemptRubricScores",
                column: "ClassroomAssignmentRubricCriterionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomAssignmentAttemptRubricScores",
                schema: "classroom");
        }
    }
}
