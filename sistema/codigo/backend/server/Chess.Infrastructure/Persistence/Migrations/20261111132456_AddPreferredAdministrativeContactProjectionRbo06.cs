using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPreferredAdministrativeContactProjectionRbo06 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsPreferred",
                schema: "administration",
                table: "AdministrativeContacts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeContacts_IsPreferred",
                schema: "administration",
                table: "AdministrativeContacts",
                column: "IsPreferred",
                unique: true,
                filter: "[IsPreferred] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AdministrativeContacts_IsPreferred",
                schema: "administration",
                table: "AdministrativeContacts");

            migrationBuilder.DropColumn(
                name: "IsPreferred",
                schema: "administration",
                table: "AdministrativeContacts");
        }
    }
}
