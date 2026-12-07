using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCourseActivityAttemptLifecycleAvEvl03 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CourseActivityAttempts",
                schema: "learning",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CourseActivityId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FinishedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseActivityAttempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseActivityAttempts_CourseActivities_CourseActivityId",
                        column: x => x.CourseActivityId,
                        principalSchema: "academy",
                        principalTable: "CourseActivities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CourseActivityAttempts_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalSchema: "academy",
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CourseActivityAttempts_CourseActivityId",
                schema: "learning",
                table: "CourseActivityAttempts",
                column: "CourseActivityId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseActivityAttempts_EnrollmentId_CourseActivityId",
                schema: "learning",
                table: "CourseActivityAttempts",
                columns: new[] { "EnrollmentId", "CourseActivityId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CourseActivityAttempts",
                schema: "learning");
        }
    }
}
