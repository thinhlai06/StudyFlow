using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Infrastructure.Modules.Cards;

internal sealed class CardConfiguration : IEntityTypeConfiguration<Card>
{
    public void Configure(EntityTypeBuilder<Card> b)
    {
        b.ToTable("Cards");
        b.Property(x => x.Front).HasMaxLength(2000).IsRequired();
        b.Property(x => x.Back).HasMaxLength(2000).IsRequired();
        b.Property(x => x.State).HasDefaultValue(CardState.New);
        b.Property(x => x.Ease).HasColumnType("numeric(4,2)").HasDefaultValue(Card.InitialEase);
        b.Property(x => x.IntervalDays).HasDefaultValue(0);
        b.Property(x => x.Reps).HasDefaultValue(0);
        b.Property(x => x.Lapses).HasDefaultValue(0);
        b.HasOne<Deck>().WithMany().HasForeignKey(x => x.DeckId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.OwnerId, x.DeckId, x.DueAt });
        b.HasIndex(x => new { x.OwnerId, x.State, x.DueAt });
    }
}
