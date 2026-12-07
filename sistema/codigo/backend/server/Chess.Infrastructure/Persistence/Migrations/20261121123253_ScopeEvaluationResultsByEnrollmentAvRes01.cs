using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ScopeEvaluationResultsByEnrollmentAvRes01 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseSheetResults_CourseSheetId_StudentUserId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.DropIndex(
                name: "IX_CourseSheetResults_StudentUserId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.AddColumn<Guid>(
                name: "EnrollmentId",
                schema: "learning",
                table: "CourseSheetResults",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE result
                SET [EnrollmentId] = candidate.[EnrollmentId]
                FROM [learning].[CourseSheetResults] AS result
                INNER JOIN [academy].[CourseSheets] AS sheet ON sheet.[Id] = result.[CourseSheetId]
                INNER JOIN [academy].[CourseActivities] AS activity ON activity.[Id] = sheet.[ActivityId]
                INNER JOIN [academy].[CourseCategories] AS category ON category.[Id] = activity.[CategoryId]
                INNER JOIN [academy].[CourseModules] AS module ON module.[Id] = category.[ModuleId]
                CROSS APPLY (
                    SELECT TOP (1) enrollment.[Id] AS [EnrollmentId]
                    FROM [academy].[Enrollments] AS enrollment
                    INNER JOIN [academy].[CourseOfferings] AS offering ON offering.[Id] = enrollment.[OfferingId]
                    LEFT JOIN [learning].[CourseActivityAttempts] AS attempt
                        ON attempt.[EnrollmentId] = enrollment.[Id]
                       AND attempt.[CourseActivityId] = activity.[Id]
                    WHERE enrollment.[StudentUserId] = result.[StudentUserId]
                      AND offering.[CourseId] = module.[CourseId]
                    ORDER BY CASE WHEN attempt.[Id] IS NULL THEN 1 ELSE 0 END,
                             enrollment.[CreatedAtUtc] DESC,
                             enrollment.[Id]
                ) AS candidate;

                IF EXISTS (SELECT 1 FROM [learning].[CourseSheetResults] WHERE [EnrollmentId] IS NULL)
                    THROW 51000, 'AV-RES-01 could not associate every historical result with an enrollment.', 1;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "EnrollmentId",
                schema: "learning",
                table: "CourseSheetResults",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_CourseSheetId",
                schema: "learning",
                table: "CourseSheetResults",
                column: "CourseSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_EnrollmentId_CourseSheetId",
                schema: "learning",
                table: "CourseSheetResults",
                columns: new[] { "EnrollmentId", "CourseSheetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_StudentUserId_CourseSheetId",
                schema: "learning",
                table: "CourseSheetResults",
                columns: new[] { "StudentUserId", "CourseSheetId" });

            migrationBuilder.AddForeignKey(
                name: "FK_CourseSheetResults_Enrollments_EnrollmentId",
                schema: "learning",
                table: "CourseSheetResults",
                column: "EnrollmentId",
                principalSchema: "academy",
                principalTable: "Enrollments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CourseSheetResults_Enrollments_EnrollmentId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.DropIndex(
                name: "IX_CourseSheetResults_CourseSheetId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.DropIndex(
                name: "IX_CourseSheetResults_EnrollmentId_CourseSheetId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.DropIndex(
                name: "IX_CourseSheetResults_StudentUserId_CourseSheetId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.DropColumn(
                name: "EnrollmentId",
                schema: "learning",
                table: "CourseSheetResults");

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_CourseSheetId_StudentUserId",
                schema: "learning",
                table: "CourseSheetResults",
                columns: new[] { "CourseSheetId", "StudentUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseSheetResults_StudentUserId",
                schema: "learning",
                table: "CourseSheetResults",
                column: "StudentUserId");
        }
    }
}
