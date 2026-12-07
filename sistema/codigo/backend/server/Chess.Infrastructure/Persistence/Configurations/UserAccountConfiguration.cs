using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("Users", "identity");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Email).HasMaxLength(254).IsRequired();
        builder.Property(item => item.NormalizedEmail).HasMaxLength(254).IsRequired();
        builder.HasIndex(item => item.NormalizedEmail).IsUnique();
        builder.Property(item => item.PendingEmail).HasMaxLength(254);
        builder.Property(item => item.DisplayName).HasMaxLength(80).IsRequired();
        builder.Property(item => item.FirstName).HasMaxLength(80).HasDefaultValue(string.Empty);
        builder.Property(item => item.LastName).HasMaxLength(80).HasDefaultValue(string.Empty);
        builder.Property(item => item.DocumentType).HasMaxLength(10);
        builder.Property(item => item.DocumentNumber).HasMaxLength(13);
        builder.Property(item => item.PhoneNumber).HasMaxLength(20);
        builder.HasOne<Chess.Domain.Academy.ReferenceCountry>().WithMany().HasForeignKey(item => item.CountryId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(item => item.UserName).HasMaxLength(32).IsRequired();
        builder.Property(item => item.NormalizedUserName).HasMaxLength(32).IsRequired();
        builder.HasIndex(item => item.NormalizedUserName).IsUnique();
        builder.Property(item => item.TermsVersion).HasMaxLength(80);
        builder.Property(item => item.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(item => item.AvatarUrl).HasMaxLength(500);
        builder.Property(item => item.DeactivationReason).HasMaxLength(500);
        builder.HasIndex(item => item.ReactivateAtUtc);
        builder.Property(item => item.SessionVersion).HasDefaultValue(1L);
        builder.HasMany(item => item.Roles)
            .WithOne()
            .HasForeignKey(item => item.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Roles).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
