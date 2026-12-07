using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMercadoPagoCheckoutProvider : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EnrollmentPayments_EnrollmentId",
                schema: "payment",
                table: "EnrollmentPayments");

            migrationBuilder.AddColumn<string>(
                name: "ProviderPaymentId",
                schema: "payment",
                table: "EnrollmentPayments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentPayments_EnrollmentId",
                schema: "payment",
                table: "EnrollmentPayments",
                column: "EnrollmentId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentPayments_ProviderPaymentId",
                schema: "payment",
                table: "EnrollmentPayments",
                column: "ProviderPaymentId",
                unique: true,
                filter: "[ProviderPaymentId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EnrollmentPayments_EnrollmentId",
                schema: "payment",
                table: "EnrollmentPayments");

            migrationBuilder.DropIndex(
                name: "IX_EnrollmentPayments_ProviderPaymentId",
                schema: "payment",
                table: "EnrollmentPayments");

            migrationBuilder.DropColumn(
                name: "ProviderPaymentId",
                schema: "payment",
                table: "EnrollmentPayments");

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentPayments_EnrollmentId",
                schema: "payment",
                table: "EnrollmentPayments",
                column: "EnrollmentId",
                unique: true);
        }
    }
}
