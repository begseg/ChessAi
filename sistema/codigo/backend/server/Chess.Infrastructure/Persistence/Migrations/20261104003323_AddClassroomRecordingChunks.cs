using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomRecordingChunks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomRecordings",
                schema: "classroom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecorderUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    NextSequence = table.Column<int>(type: "int", nullable: false),
                    TotalBytes = table.Column<long>(type: "bigint", nullable: false),
                    ManifestChecksum = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomRecordings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassroomRecordings_ClassroomSessions_ClassroomSessionId",
                        column: x => x.ClassroomSessionId,
                        principalSchema: "classroom",
                        principalTable: "ClassroomSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ClassroomRecordings_Users_RecorderUserId",
                        column: x => x.RecorderUserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ClassroomRecordingChunks",
                schema: "classroom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomRecordingId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    ByteCount = table.Column<long>(type: "bigint", nullable: false),
                    Checksum = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Payload = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomRecordingChunks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassroomRecordingChunks_ClassroomRecordings_ClassroomRecordingId",
                        column: x => x.ClassroomRecordingId,
                        principalSchema: "classroom",
                        principalTable: "ClassroomRecordings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomRecordingChunks_ClassroomRecordingId_Sequence",
                schema: "classroom",
                table: "ClassroomRecordingChunks",
                columns: new[] { "ClassroomRecordingId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomRecordings_ClassroomSessionId",
                schema: "classroom",
                table: "ClassroomRecordings",
                column: "ClassroomSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomRecordings_ClassroomSessionId_Status",
                schema: "classroom",
                table: "ClassroomRecordings",
                columns: new[] { "ClassroomSessionId", "Status" },
                unique: true,
                filter: "[Status] = 'Recording'");

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomRecordings_RecorderUserId",
                schema: "classroom",
                table: "ClassroomRecordings",
                column: "RecorderUserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomRecordingChunks",
                schema: "classroom");

            migrationBuilder.DropTable(
                name: "ClassroomRecordings",
                schema: "classroom");
        }
    }
}
