using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecoverLegacyXmlContractIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The prior local reversal restored a schema whose FK names can
            // vary by the already-applied recovery history. Remove only the
            // staging relationships for these three evidence tables, then
            // recreate the explicit target relationships below.
            migrationBuilder.Sql("DECLARE @sql nvarchar(max) = N''; SELECT @sql += N'ALTER TABLE [migration].[LegacyWorkflowActivityDispositionReviews] DROP CONSTRAINT ' + QUOTENAME([name]) + N';' FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'[migration].[LegacyWorkflowActivityDispositionReviews]') AND referenced_object_id = OBJECT_ID(N'[migration].[LegacyXmlStaging]'); IF LEN(@sql) > 0 EXEC sp_executesql @sql;");
            migrationBuilder.Sql("DECLARE @sql nvarchar(max) = N''; SELECT @sql += N'ALTER TABLE [migration].[LegacyWorkflowDispositionReviews] DROP CONSTRAINT ' + QUOTENAME([name]) + N';' FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'[migration].[LegacyWorkflowDispositionReviews]') AND referenced_object_id = OBJECT_ID(N'[migration].[LegacyXmlStaging]'); IF LEN(@sql) > 0 EXEC sp_executesql @sql;");
            migrationBuilder.Sql("DECLARE @sql nvarchar(max) = N''; SELECT @sql += N'ALTER TABLE [migration].[LegacyXmlTableMappingReviews] DROP CONSTRAINT ' + QUOTENAME([name]) + N';' FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'[migration].[LegacyXmlTableMappingReviews]') AND referenced_object_id = OBJECT_ID(N'[migration].[LegacyXmlStaging]'); IF LEN(@sql) > 0 EXEC sp_executesql @sql;");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256] ON [migration].[LegacyXmlTableMappingReviews];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256] ON [migration].[LegacyWorkflowDispositionReviews];");
            migrationBuilder.Sql("DROP INDEX IF EXISTS [IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256] ON [migration].[LegacyWorkflowActivityDispositionReviews];");

            migrationBuilder.Sql("IF COL_LENGTH(N'[migration].[LegacyXmlStaging]', N'TableContractId') IS NULL ALTER TABLE [migration].[LegacyXmlStaging] ADD [TableContractId] nvarchar(300) NOT NULL CONSTRAINT [DF_LegacyXmlStaging_TableContractId_Recovery] DEFAULT N'';");
            migrationBuilder.Sql("IF COL_LENGTH(N'[migration].[LegacyWorkflowDispositionReviews]', N'StagingKind') IS NULL ALTER TABLE [migration].[LegacyWorkflowDispositionReviews] ADD [StagingKind] nvarchar(40) NOT NULL CONSTRAINT [DF_LegacyWorkflowDispositionReviews_StagingKind_Recovery] DEFAULT N'Workflow';");
            migrationBuilder.Sql("IF COL_LENGTH(N'[migration].[LegacyWorkflowActivityDispositionReviews]', N'StagingKind') IS NULL ALTER TABLE [migration].[LegacyWorkflowActivityDispositionReviews] ADD [StagingKind] nvarchar(40) NOT NULL CONSTRAINT [DF_LegacyWorkflowActivityDispositionReviews_StagingKind_Recovery] DEFAULT N'Workflow';");

            // This recovery operates only on local staging evidence. A Table
            // anchor is derived from the already inspected local identifier;
            // no legacy file or database is read during the migration.
            migrationBuilder.Sql("UPDATE [migration].[LegacyXmlStaging] SET [TableContractId] = ISNULL([Identifier], '') WHERE [Kind] = 'Table';");

            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE [name] = N'AK_LegacyXmlStaging_Id_ContentSha256_Kind' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyXmlStaging]')) ALTER TABLE [migration].[LegacyXmlStaging] ADD CONSTRAINT [AK_LegacyXmlStaging_Id_ContentSha256_Kind] UNIQUE ([Id], [ContentSha256], [Kind]);");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE [name] = N'AK_LegacyXmlStaging_Id_ContentSha256_TableContractId' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyXmlStaging]')) ALTER TABLE [migration].[LegacyXmlStaging] ADD CONSTRAINT [AK_LegacyXmlStaging_Id_ContentSha256_TableContractId] UNIQUE ([Id], [ContentSha256], [TableContractId]);");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256_TableId' AND object_id = OBJECT_ID(N'[migration].[LegacyXmlTableMappingReviews]')) CREATE INDEX [IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256_TableId] ON [migration].[LegacyXmlTableMappingReviews] ([StagingId], [ContentSha256], [TableId]);");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE [name] = N'CK_LegacyXmlTableMappingReviews_TableId' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyXmlTableMappingReviews]')) ALTER TABLE [migration].[LegacyXmlTableMappingReviews] ADD CONSTRAINT [CK_LegacyXmlTableMappingReviews_TableId] CHECK (LEN(LTRIM(RTRIM([TableId]))) > 0);");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE [name] = N'CK_LegacyXmlStaging_TableContractAnchor' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyXmlStaging]')) ALTER TABLE [migration].[LegacyXmlStaging] ADD CONSTRAINT [CK_LegacyXmlStaging_TableContractAnchor] CHECK (([Kind] = 'Table' AND [TableContractId] = ISNULL([Identifier], '')) OR ([Kind] <> 'Table' AND [TableContractId] = ''));");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256_StagingKind' AND object_id = OBJECT_ID(N'[migration].[LegacyWorkflowDispositionReviews]')) CREATE INDEX [IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256_StagingKind] ON [migration].[LegacyWorkflowDispositionReviews] ([StagingId], [ContentSha256], [StagingKind]);");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE [name] = N'CK_LegacyWorkflowDispositionReviews_StagingKind' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyWorkflowDispositionReviews]')) ALTER TABLE [migration].[LegacyWorkflowDispositionReviews] ADD CONSTRAINT [CK_LegacyWorkflowDispositionReviews_StagingKind] CHECK ([StagingKind] = 'Workflow');");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE [name] = N'IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256_StagingKind' AND object_id = OBJECT_ID(N'[migration].[LegacyWorkflowActivityDispositionReviews]')) CREATE INDEX [IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256_StagingKind] ON [migration].[LegacyWorkflowActivityDispositionReviews] ([StagingId], [ContentSha256], [StagingKind]);");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE [name] = N'CK_LegacyWorkflowActivityDispositionReviews_StagingKind' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyWorkflowActivityDispositionReviews]')) ALTER TABLE [migration].[LegacyWorkflowActivityDispositionReviews] ADD CONSTRAINT [CK_LegacyWorkflowActivityDispositionReviews_StagingKind] CHECK ([StagingKind] = 'Workflow');");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE [name] = N'CK_LegacyCourseImportRows_Disposition' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyCourseImportRows]')) ALTER TABLE [migration].[LegacyCourseImportRows] ADD CONSTRAINT [CK_LegacyCourseImportRows_Disposition] CHECK ([Disposition] IN ('Imported', 'Skipped', 'Quarantined'));");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE [name] = N'CK_LegacyCountryImportRows_Disposition' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyCountryImportRows]')) ALTER TABLE [migration].[LegacyCountryImportRows] ADD CONSTRAINT [CK_LegacyCountryImportRows_Disposition] CHECK ([Disposition] IN ('Imported', 'Skipped', 'Quarantined'));");
            migrationBuilder.Sql("IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE [name] = N'CK_LegacyAcademyImportRows_Disposition' AND parent_object_id = OBJECT_ID(N'[migration].[LegacyAcademyImportRows]')) ALTER TABLE [migration].[LegacyAcademyImportRows] ADD CONSTRAINT [CK_LegacyAcademyImportRows_Disposition] CHECK ([Disposition] IN ('Imported', 'Skipped', 'Quarantined'));");

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                columns: new[] { "StagingId", "ContentSha256", "StagingKind" },
                principalSchema: "migration",
                principalTable: "LegacyXmlStaging",
                principalColumns: new[] { "Id", "ContentSha256", "Kind" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                columns: new[] { "StagingId", "ContentSha256", "StagingKind" },
                principalSchema: "migration",
                principalTable: "LegacyXmlStaging",
                principalColumns: new[] { "Id", "ContentSha256", "Kind" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256_TableId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "StagingId", "ContentSha256", "TableId" },
                principalSchema: "migration",
                principalTable: "LegacyXmlStaging",
                principalColumns: new[] { "Id", "ContentSha256", "TableContractId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews");

            migrationBuilder.DropForeignKey(
                name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256_TableId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256_TableId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyXmlTableMappingReviews_TableId",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LegacyXmlStaging_Id_ContentSha256_Kind",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_LegacyXmlStaging_Id_ContentSha256_TableContractId",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyXmlStaging_TableContractAnchor",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropIndex(
                name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyWorkflowDispositionReviews_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews");

            migrationBuilder.DropIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyWorkflowActivityDispositionReviews_StagingKind",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCourseImportRows_Disposition",
                schema: "migration",
                table: "LegacyCourseImportRows");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyCountryImportRows_Disposition",
                schema: "migration",
                table: "LegacyCountryImportRows");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LegacyAcademyImportRows_Disposition",
                schema: "migration",
                table: "LegacyAcademyImportRows");

            migrationBuilder.DropColumn(
                name: "TableContractId",
                schema: "migration",
                table: "LegacyXmlStaging");

            migrationBuilder.DropColumn(
                name: "StagingKind",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews");

            migrationBuilder.DropColumn(
                name: "StagingKind",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews");

            migrationBuilder.CreateIndex(
                name: "IX_LegacyXmlTableMappingReviews_StagingId_ContentSha256",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "StagingId", "ContentSha256" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowDispositionReviews_StagingId_ContentSha256",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                columns: new[] { "StagingId", "ContentSha256" });

            migrationBuilder.CreateIndex(
                name: "IX_LegacyWorkflowActivityDispositionReviews_StagingId_ContentSha256",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                columns: new[] { "StagingId", "ContentSha256" });

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyWorkflowActivityDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256",
                schema: "migration",
                table: "LegacyWorkflowActivityDispositionReviews",
                columns: new[] { "StagingId", "ContentSha256" },
                principalSchema: "migration",
                principalTable: "LegacyXmlStaging",
                principalColumns: new[] { "Id", "ContentSha256" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyWorkflowDispositionReviews_LegacyXmlStaging_StagingId_ContentSha256",
                schema: "migration",
                table: "LegacyWorkflowDispositionReviews",
                columns: new[] { "StagingId", "ContentSha256" },
                principalSchema: "migration",
                principalTable: "LegacyXmlStaging",
                principalColumns: new[] { "Id", "ContentSha256" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LegacyXmlTableMappingReviews_LegacyXmlStaging_StagingId_ContentSha256",
                schema: "migration",
                table: "LegacyXmlTableMappingReviews",
                columns: new[] { "StagingId", "ContentSha256" },
                principalSchema: "migration",
                principalTable: "LegacyXmlStaging",
                principalColumns: new[] { "Id", "ContentSha256" },
                onDelete: ReferentialAction.Restrict);
        }
    }
}
