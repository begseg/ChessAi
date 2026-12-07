using Chess.Domain.Games;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

internal sealed class GameConfiguration : IEntityTypeConfiguration<Game>
{
    public void Configure(EntityTypeBuilder<Game> builder)
    {
        builder.ToTable("Games", "game");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Variant).HasMaxLength(40).IsRequired();
        builder.Property(item => item.TimeControl).HasMaxLength(40).IsRequired();
        builder.Property(item => item.Origin).HasMaxLength(40).HasDefaultValue("Direct").IsRequired();
        builder.Property(item => item.IsRated).HasDefaultValue(true);
        builder.Property(item => item.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(item => item.CurrentFen).HasMaxLength(200).IsRequired();
        builder.Property(item => item.InitialFen).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Pgn).HasColumnType("nvarchar(max)");
        builder.Property(item => item.Result).HasMaxLength(20);
        builder.Property(item => item.TerminationReason).HasMaxLength(40);
        builder.HasIndex(item => item.DrawOfferByPlayerId).HasFilter("[DrawOfferByPlayerId] IS NOT NULL");
        builder.Property(item => item.IsClockPaused).HasDefaultValue(false);
        builder.Property(item => item.RowVersion).IsRowVersion();
        builder.HasIndex(item => item.RematchOfGameId).IsUnique().HasFilter("[RematchOfGameId] IS NOT NULL");
        builder.HasIndex(item => new { item.WhitePlayerId, item.CreationCommandId }).IsUnique().HasFilter("[CreationCommandId] IS NOT NULL");
        // The availability guard reads either color for active games. Keep each side narrow
        // so direct games and challenge acceptance do not scan historical finished games.
        builder.HasIndex(item => item.WhitePlayerId).HasFilter("[Status] = 'Active'");
        builder.HasIndex(item => item.BlackPlayerId).HasFilter("[Status] = 'Active'");
        builder.HasOne<Game>().WithMany().HasForeignKey(item => item.RematchOfGameId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.WhitePlayerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.BlackPlayerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(item => item.Moves)
            .WithOne()
            .HasForeignKey(item => item.GameId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(item => item.Moves).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
