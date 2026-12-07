using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionCancellationTrace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CancellationNote",
                schema: "payment",
                table: "EnrollmentSubscriptions",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "CancelledByUserId",
                schema: "payment",
                table: "EnrollmentSubscriptions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EnrollmentSubscriptions_CancelledByUserId",
                schema: "payment",
                table: "EnrollmentSubscriptions",
                column: "CancelledByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_EnrollmentSubscriptions_Users_CancelledByUserId",
                schema: "payment",
                table: "EnrollmentSubscriptions",
                column: "CancelledByUserId",
                principalSchema: "identity",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EnrollmentSubscriptions_Users_CancelledByUserId",
                schema: "payment",
                table: "EnrollmentSubscriptions");

            migrationBuilder.DropIndex(
                name: "IX_EnrollmentSubscriptions_CancelledByUserId",
                schema: "payment",
                table: "EnrollmentSubscriptions");

            migrationBuilder.DropColumn(
                name: "CancellationNote",
                schema: "payment",
                table: "EnrollmentSubscriptions");

            migrationBuilder.DropColumn(
                name: "CancelledByUserId",
                schema: "payment",
                table: "EnrollmentSubscriptions");
        }
    }
}
