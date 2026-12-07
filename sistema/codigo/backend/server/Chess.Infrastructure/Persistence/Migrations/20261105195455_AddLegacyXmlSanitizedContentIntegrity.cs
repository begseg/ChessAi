using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyXmlSanitizedContentIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SanitizedContentSha256",
                schema: "migration",
                table: "LegacyXmlStaging",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            // SQL Server stores nvarchar as UTF-16LE. This is intentionally the
            // same byte representation used by LegacyXmlInspection when staging
            // new redacted XML, so existing local evidence can be verified too.
            migrationBuilder.Sql("""
                UPDATE [migration].[LegacyXmlStaging]
                SET [SanitizedContentSha256] = CONVERT(varchar(64), HASHBYTES('SHA2_256', CONVERT(varbinary(max), [SanitizedXml])), 2)
                WHERE [SanitizedContentSha256] IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "SanitizedContentSha256",
                schema: "migration",
                table: "LegacyXmlStaging",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_LegacyXmlStaging_SanitizedContentSha256",
                schema: "migration",
                table: "LegacyXmlStaging",
                sql: "LEN([SanitizedContentSha256]) = 64 AND [SanitizedContentSha256] NOT LIKE '%[^0-9A-F]%'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyXmlStaging_SanitizedContentSha256",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropColumn(
                name: "SanitizedContentSha256",
                schema: "migration",
                table: "LegacyXmlStaging");
        }
    }
}
