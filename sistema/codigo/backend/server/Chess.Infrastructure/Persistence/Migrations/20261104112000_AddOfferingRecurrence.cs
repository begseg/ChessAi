using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    [DbContext(typeof(ChessDbContext))]
    [Migration("20261104112000_AddOfferingRecurrence")]
    public partial class AddOfferingRecurrence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PaymentFrequency",
                schema: "academy",
                table: "CourseOfferings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentFrequencyUnit",
                schema: "academy",
                table: "CourseOfferings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PaymentMode",
                schema: "academy",
                table: "CourseOfferings",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "OneTime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "PaymentFrequency", schema: "academy", table: "CourseOfferings");
            migrationBuilder.DropColumn(name: "PaymentFrequencyUnit", schema: "academy", table: "CourseOfferings");
            migrationBuilder.DropColumn(name: "PaymentMode", schema: "academy", table: "CourseOfferings");
        }
    }
}
