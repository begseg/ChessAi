using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddClassroomAssignmentRubricCriteria : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ClassroomAssignmentRubricCriteria",
                schema: "classroom",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClassroomAssignmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    MaximumScore = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassroomAssignmentRubricCriteria", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassroomAssignmentRubricCriteria_ClassroomAssignments_ClassroomAssignmentId",
                        column: x => x.ClassroomAssignmentId,
                        principalSchema: "classroom",
                        principalTable: "ClassroomAssignments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassroomAssignmentRubricCriteria_ClassroomAssignmentId_SortOrder",
                schema: "classroom",
                table: "ClassroomAssignmentRubricCriteria",
                columns: new[] { "ClassroomAssignmentId", "SortOrder" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassroomAssignmentRubricCriteria",
                schema: "classroom");
        }
    }
}
