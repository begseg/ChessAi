using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomRecordingRetentionAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomRecordingRetentionEvents",
                schema: "audit",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomRecordingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FragmentCount = table.Column<int>(type: "int", nullable: false),
                    TotalBytes = table.Column<long>(type: "bigint", nullable: false),
                    ExpiredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RemovedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomRecordingRetentionEvents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomRecordingRetentionEvents_ClassroomSessionId",
                schema: "audit",
                table: "ClassroomRecordingRetentionEvents",
                column: "ClassroomSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomRecordingRetentionEvents_RemovedAtUtc",
                schema: "audit",
                table: "ClassroomRecordingRetentionEvents",
                column: "RemovedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomRecordingRetentionEvents",
                schema: "audit");
        }
    }
}
