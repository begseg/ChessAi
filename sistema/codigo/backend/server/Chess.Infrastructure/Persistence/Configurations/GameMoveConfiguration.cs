using Chess.Domain.Games;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

internal sealed class GameMoveConfiguration : IEntityTypeConfiguration<GameMove>
{
    public void Configure(EntityTypeBuilder<GameMove> builder)
    {
        builder.ToTable("GameMoves", "game");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.From).HasMaxLength(2).IsRequired();
        builder.Property(item => item.To).HasMaxLength(2).IsRequired();
        builder.Property(item => item.Promotion).HasMaxLength(1);
        builder.Property(item => item.San).HasMaxLength(20).IsRequired();
        builder.Property(item => item.FenAfter).HasMaxLength(200).IsRequired();
        builder.Property(item => item.PgnAfter).HasColumnType("nvarchar(max)");
        builder.HasIndex(item => new { item.GameId, item.Ply }).IsUnique();
        builder.HasIndex(item => item.CommandId).IsUnique();
    }
}
