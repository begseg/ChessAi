using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [Microsoft.EntityFrameworkCore.Infrastructure.DbContext(typeof(ChessDbContext))]
    [Microsoft.EntityFrameworkCore.Migrations.Migration("20261104123037_AddEnrollmentSubscriptions")]
    public partial class AddEnrollmentSubscriptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EnrollmentSubscriptions",
                schema: "payment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EnrollmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StudentUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    Frequency = table.Column<int>(type: "int", nullable: false),
                    FrequencyUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExternalSubscriptionId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrollmentSubscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EnrollmentSubscriptions_Enrollments_EnrollmentId",
                        column: x => x.EnrollmentId,
                        principalSchema: "academy",
                        principalTable: "Enrollments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentSubscriptions_AcademyId_Status",
                schema: "payment",
                table: "EnrollmentSubscriptions",
                columns: new[] { "AcademyId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentSubscriptions_EnrollmentId",
                schema: "payment",
                table: "EnrollmentSubscriptions",
                column: "EnrollmentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentSubscriptions_ExternalSubscriptionId",
                schema: "payment",
                table: "EnrollmentSubscriptions",
                column: "ExternalSubscriptionId",
                unique: true,
                filter: "[ExternalSubscriptionId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EnrollmentSubscriptions",
                schema: "payment");
        }
    }
}
