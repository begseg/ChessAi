using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations;

[DbContext(typeof(ChessDbContext))]
[Migration("20261105221620_AddLegacyTableReviewStagingContractIntegrity")]
public partial class AddLegacyTableReviewStagingContractIntegrity : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews");
        migrationBuilder.DropIndex(name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews");
        migrationBuilder.AddColumn<string>(name: "TableContractId", schema: "migration", table: "LegacyXmlStaging", type: "nvarchar(300)", maxLength: 300, nullable: false, defaultValue: "");
        migrationBuilder.Sql("UPDATE [migration].[LegacyXmlStaging] SET [TableContractId] = ISNULL([Identifier], '') WHERE [Kind] = 'Table';");
        migrationBuilder.AddUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256_TableContractId", schema: "migration", table: "LegacyXmlStaging", columns: new[] { "Id", "ContentSha256", "TableContractId" });
        migrationBuilder.CreateIndex(name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256_TableId", schema: "migration", table: "LegacyXmlTableMappingReviews", columns: new[] { "StagingId", "ContentSha256", "TableId" });
        migrationBuilder.AddCheckConstraint(name: "CK_LegacyXmlTableMappingReviews_TableId", schema: "migration", table: "LegacyXmlTableMappingReviews", sql: "LEN(LTRIM(RTRIM([TableId]))) > 0");
        migrationBuilder.AddCheckConstraint(name: "CK_LegacyXmlStaging_TableContractAnchor", schema: "migration", table: "LegacyXmlStaging", sql: "([Kind] = 'Table' AND [TableContractId] = ISNULL([Identifier], '')) OR ([Kind] <> 'Table' AND [TableContractId] = '')");
        migrationBuilder.AddForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256_TableId", schema: "migration", table: "LegacyXmlTableMappingReviews", columns: new[] { "StagingId", "ContentSha256", "TableId" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256", "TableContractId" }, onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256_TableId", schema: "migration", table: "LegacyXmlTableMappingReviews");
        migrationBuilder.DropIndex(name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256_TableId", schema: "migration", table: "LegacyXmlTableMappingReviews");
        migrationBuilder.DropCheckConstraint(name: "CK_LegacyXmlTableMappingReviews_TableId", schema: "migration", table: "LegacyXmlTableMappingReviews");
        migrationBuilder.DropUniqueConstraint(name: "AK_LegacyXmlStaging_Id_ContentSha256_TableContractId", schema: "migration", table: "LegacyXmlStaging");
        migrationBuilder.DropCheckConstraint(name: "CK_LegacyXmlStaging_TableContractAnchor", schema: "migration", table: "LegacyXmlStaging");
        migrationBuilder.DropColumn(name: "TableContractId", schema: "migration", table: "LegacyXmlStaging");
        migrationBuilder.CreateIndex(name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews", columns: new[] { "StagingId", "ContentSha256" });
        migrationBuilder.AddForeignKey(name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256", schema: "migration", table: "LegacyXmlTableMappingReviews", columns: new[] { "StagingId", "ContentSha256" }, principalSchema: "migration", principalTable: "LegacyXmlStaging", principalColumns: new[] { "Id", "ContentSha256" }, onDelete: ReferentialAction.Restrict);
    }
}
