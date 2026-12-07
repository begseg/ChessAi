using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixStudyVariationSiblingOrderIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_StudyVariations_StudyChapterId_SortOrder",
                schema: "study",
                table: "StudyVariations",
                columns: new[] { "StudyChapterId", "SortOrder" },
                unique: true,
                filter: "[ParentVariationId] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StudyVariations_StudyChapterId_SortOrder",
                schema: "study",
                table: "StudyVariations");
        }
    }
}
