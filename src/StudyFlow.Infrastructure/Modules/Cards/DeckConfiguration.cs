using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Infrastructure.Modules.Cards;

internal sealed class DeckConfiguration : IEntityTypeConfiguration<Deck>
{
    public void Configure(EntityTypeBuilder<Deck> b)
    {
        b.ToTable("Decks");
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.NewPerDay).HasDefaultValue((short)20);
        b.Property(x => x.ReviewPerDay).HasDefaultValue((short)200);
        b.HasIndex(x => new { x.OwnerId, x.Name });
    }
}
