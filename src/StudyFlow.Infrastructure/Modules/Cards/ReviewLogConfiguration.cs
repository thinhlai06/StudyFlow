using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Cards;

namespace StudyFlow.Infrastructure.Modules.Cards;

internal sealed class ReviewLogConfiguration : IEntityTypeConfiguration<ReviewLog>
{
    public void Configure(EntityTypeBuilder<ReviewLog> b)
    {
        b.ToTable("ReviewLogs", t => t.HasCheckConstraint("CK_ReviewLogs_Grade", "\"Grade\" BETWEEN 1 AND 4"));
        b.HasOne<Card>().WithMany().HasForeignKey(x => x.CardId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.OwnerId, x.CardId, x.ReviewedAt });
        b.HasIndex(x => new { x.OwnerId, x.ReviewedAt });
    }
}
