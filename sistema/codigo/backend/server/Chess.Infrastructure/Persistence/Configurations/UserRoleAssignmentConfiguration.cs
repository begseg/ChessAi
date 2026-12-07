using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

internal sealed class UserRoleAssignmentConfiguration : IEntityTypeConfiguration<UserRoleAssignment>
{
    public void Configure(EntityTypeBuilder<UserRoleAssignment> builder)
    {
        builder.ToTable("UserRoles", "identity");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Role).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.HasIndex(item => new { item.UserId, item.Role }).IsUnique();
    }
}
