using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEvaluationQuestionSequenceAvEvl06 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "QuestionSequence",
                schema: "learning",
                table: "CourseActivityAttempts",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: false,
                defaultValue: "");

            // Existing attempts predate the durable sequence. Preserve their usability by assigning
            // the authored order once; new attempts receive an enrollment-specific randomized order.
            migrationBuilder.Sql(
                """
                UPDATE attempt
                SET QuestionSequence = ISNULL(sequence.Value, '')
                FROM learning.CourseActivityAttempts AS attempt
                OUTER APPLY (
                    SELECT STRING_AGG(CONVERT(nvarchar(max), ordered.Id), ',') WITHIN GROUP (ORDER BY ordered.SortOrder, ordered.Id) AS Value
                    FROM academy.CourseSheets AS ordered
                    WHERE ordered.ActivityId = attempt.CourseActivityId
                ) AS sequence;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "QuestionSequence",
                schema: "learning",
                table: "CourseActivityAttempts");
        }
    }
}
