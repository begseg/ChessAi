using Chess.Domain.Games;
using Chess.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Chess.Infrastructure.Persistence.Configurations;

internal sealed class ActiveGameParticipantConfiguration : IEntityTypeConfiguration<ActiveGameParticipant>
{
    public void Configure(EntityTypeBuilder<ActiveGameParticipant> builder)
    {
        builder.ToTable("ActiveGameParticipants", "game");
        builder.HasKey(item => item.Id);
        builder.HasIndex(item => item.UserId).IsUnique();
        // A game owns exactly two participant reservations. Only UserId is exclusive across
        // active games; GameId is an indexed lookup key, not a unique value.
        builder.HasIndex(item => item.GameId);
        builder.HasOne<Game>().WithMany().HasForeignKey(item => item.GameId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<UserAccount>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}
