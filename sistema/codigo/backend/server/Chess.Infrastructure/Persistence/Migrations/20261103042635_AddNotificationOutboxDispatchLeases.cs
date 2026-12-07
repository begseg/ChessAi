using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationOutboxDispatchLeases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "DispatchLeaseExpiresAtUtc",
                schema: "notification",
                table: "OutboxMessages",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DispatchLeaseId",
                schema: "notification",
                table: "OutboxMessages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutboxMessages_DeliveredAtUtc_DispatchLeaseExpiresAtUtc_OccurredAtUtc",
                schema: "notification",
                table: "OutboxMessages",
                columns: new[] { "DeliveredAtUtc", "DispatchLeaseExpiresAtUtc", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_OutboxMessages_DeliveredAtUtc_DispatchLeaseExpiresAtUtc_OccurredAtUtc",
                schema: "notification",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "DispatchLeaseExpiresAtUtc",
                schema: "notification",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "DispatchLeaseId",
                schema: "notification",
                table: "OutboxMessages");
        }
    }
}
