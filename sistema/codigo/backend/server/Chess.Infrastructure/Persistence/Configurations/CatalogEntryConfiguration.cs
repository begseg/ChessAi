using Chess.Domain.Content;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;
internal sealed class CatalogEntryConfiguration : IEntityTypeConfiguration<CatalogEntry>
{
    public void Configure(EntityTypeBuilder<CatalogEntry> builder)
    { builder.ToTable("CatalogEntries", "content"); builder.HasKey(x => x.Id); builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30); builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20); builder.Property(x => x.Code).HasMaxLength(80); builder.Property(x => x.Name).HasMaxLength(160); builder.Property(x => x.Description).HasMaxLength(2000); builder.Property(x => x.ConfigurationJson).HasColumnType("nvarchar(max)"); builder.Property(x => x.RowVersion).IsRowVersion(); builder.HasIndex(x => new { x.Kind, x.Code }).IsUnique(); builder.HasIndex(x => new { x.ParentId, x.SortOrder }); }
}
