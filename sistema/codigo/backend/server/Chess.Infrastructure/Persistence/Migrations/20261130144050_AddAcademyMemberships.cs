using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademyMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AcademyMemberships",
                schema: "academy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    JoinedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LeftAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademyMemberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcademyMemberships_Academies_AcademyId",
                        column: x => x.AcademyId,
                        principalSchema: "academy",
                        principalTable: "Academies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AcademyMemberships_Users_UserId",
                        column: x => x.UserId,
                        principalSchema: "identity",
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.Sql("""
                INSERT INTO [academy].[AcademyMemberships] ([Id], [AcademyId], [UserId], [JoinedAtUtc], [LeftAtUtc])
                SELECT NEWID(), [AcademyId], [StudentUserId], MIN([CreatedAtUtc]), NULL
                FROM [academy].[Enrollments]
                WHERE [Status] <> 'Cancelled'
                GROUP BY [AcademyId], [StudentUserId];
                """);

            migrationBuilder.CreateIndex(
                name: "IX_AcademyMemberships_AcademyId_UserId",
                schema: "academy",
                table: "AcademyMemberships",
                columns: new[] { "AcademyId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AcademyMemberships_UserId_LeftAtUtc",
                schema: "academy",
                table: "AcademyMemberships",
                columns: new[] { "UserId", "LeftAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AcademyMemberships",
                schema: "academy");
        }
    }
}
