using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomRecordingRetentionAuditUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ClassroomRecordingRetentionEvents_ClassroomRecordingId",
                schema: "audit",
                table: "ClassroomRecordingRetentionEvents",
                column: "ClassroomRecordingId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ClassroomRecordingRetentionEvents_ClassroomRecordingId",
                schema: "audit",
                table: "ClassroomRecordingRetentionEvents");
        }
    }
}
