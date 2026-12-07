using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseDeploymentHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "DatabaseDeploymentHistory",
                schema: "dbo",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EnvironmentName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DeploymentId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ArtifactSha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ManifestSchemaVersion = table.Column<int>(type: "int", nullable: false),
                    AppliedMigrationCount = table.Column<int>(type: "int", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VerificationEvidence = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DatabaseDeploymentHistory", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DatabaseDeploymentHistory_EnvironmentName_DeploymentId",
                schema: "dbo",
                table: "DatabaseDeploymentHistory",
                columns: new[] { "EnvironmentName", "DeploymentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DatabaseDeploymentHistory_EnvironmentName_PublishedAtUtc",
                schema: "dbo",
                table: "DatabaseDeploymentHistory",
                columns: new[] { "EnvironmentName", "PublishedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DatabaseDeploymentHistory",
                schema: "dbo");
        }
    }
}
