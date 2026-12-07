using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GeneralizeClassroomResultPublicationsAvRes03 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CourseActivityId",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResultType",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "exercise");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomExerciseResultPublications_ClassroomSessionId_CourseActivityId_PublishedAtUtc",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications",
                columns: new[] { "ClassroomSessionId", "CourseActivityId", "PublishedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomExerciseResultPublications_CourseActivityId",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications",
                column: "CourseActivityId");

            migrationBuilder.AddForeignKey(
                name: "FK_ClassroomExerciseResultPublications_CourseActivities_CourseActivityId",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications",
                column: "CourseActivityId",
                principalSchema: "academy",
                principalTable: "CourseActivities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ClassroomExerciseResultPublications_CourseActivities_CourseActivityId",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications");

            migrationBuilder.DropIndex(
                name: "IX_ClassroomExerciseResultPublications_ClassroomSessionId_CourseActivityId_PublishedAtUtc",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications");

            migrationBuilder.DropIndex(
                name: "IX_ClassroomExerciseResultPublications_CourseActivityId",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications");

            migrationBuilder.DropColumn(
                name: "CourseActivityId",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications");

            migrationBuilder.DropColumn(
                name: "ResultType",
                schema: "classroom",
                table: "ClassroomExerciseResultPublications");
        }
    }
}
