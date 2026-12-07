using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLegacyImportBatchLifecycleAuditConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(name: "CK_LegacyCountryImportBatches_LifecycleAudit", schema: "migration", table: "LegacyCountryImportBatches", sql: "([LifecycleState] = 'Active' AND [RevertedByUserId] IS NULL AND [RevertedAtUtc] IS NULL AND [RestoredByUserId] IS NULL AND [RestoredAtUtc] IS NULL) OR ([LifecycleState] = 'Reverted' AND [RevertedByUserId] IS NOT NULL AND [RevertedAtUtc] IS NOT NULL AND [RestoredByUserId] IS NULL AND [RestoredAtUtc] IS NULL) OR ([LifecycleState] = 'Active' AND [RevertedByUserId] IS NOT NULL AND [RevertedAtUtc] IS NOT NULL AND [RestoredByUserId] IS NOT NULL AND [RestoredAtUtc] IS NOT NULL AND [RestoredAtUtc] >= [RevertedAtUtc])");
            migrationBuilder.AddCheckConstraint(name: "CK_LegacyAcademyImportBatches_LifecycleAudit", schema: "migration", table: "LegacyAcademyImportBatches", sql: "([LifecycleState] = 'Active' AND [RevertedByUserId] IS NULL AND [RevertedAtUtc] IS NULL AND [RestoredByUserId] IS NULL AND [RestoredAtUtc] IS NULL) OR ([LifecycleState] = 'Reverted' AND [RevertedByUserId] IS NOT NULL AND [RevertedAtUtc] IS NOT NULL AND [RestoredByUserId] IS NULL AND [RestoredAtUtc] IS NULL) OR ([LifecycleState] = 'Active' AND [RevertedByUserId] IS NOT NULL AND [RevertedAtUtc] IS NOT NULL AND [RestoredByUserId] IS NOT NULL AND [RestoredAtUtc] IS NOT NULL AND [RestoredAtUtc] >= [RevertedAtUtc])");
            migrationBuilder.AddCheckConstraint(name: "CK_LegacyCourseImportBatches_LifecycleAudit", schema: "migration", table: "LegacyCourseImportBatches", sql: "([LifecycleState] = 'Active' AND [RevertedByUserId] IS NULL AND [RevertedAtUtc] IS NULL AND [RestoredByUserId] IS NULL AND [RestoredAtUtc] IS NULL) OR ([LifecycleState] = 'Reverted' AND [RevertedByUserId] IS NOT NULL AND [RevertedAtUtc] IS NOT NULL AND [RestoredByUserId] IS NULL AND [RestoredAtUtc] IS NULL) OR ([LifecycleState] = 'Active' AND [RevertedByUserId] IS NOT NULL AND [RevertedAtUtc] IS NOT NULL AND [RestoredByUserId] IS NOT NULL AND [RestoredAtUtc] IS NOT NULL AND [RestoredAtUtc] >= [RevertedAtUtc])");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(name: "CK_LegacyCountryImportBatches_LifecycleAudit", schema: "migration", table: "LegacyCountryImportBatches");
            migrationBuilder.DropCheckConstraint(name: "CK_LegacyAcademyImportBatches_LifecycleAudit", schema: "migration", table: "LegacyAcademyImportBatches");
            migrationBuilder.DropCheckConstraint(name: "CK_LegacyCourseImportBatches_LifecycleAudit", schema: "migration", table: "LegacyCourseImportBatches");
        }
    }
}
