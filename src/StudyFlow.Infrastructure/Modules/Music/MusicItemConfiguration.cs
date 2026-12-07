using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Music;

namespace StudyFlow.Infrastructure.Modules.Music;

internal sealed class MusicItemConfiguration : IEntityTypeConfiguration<MusicItem>
{
    public void Configure(EntityTypeBuilder<MusicItem> b)
    {
        b.ToTable("MusicItems", t => t.HasCheckConstraint(
            "CK_MusicItems_OneSource",
            "(\"VideoId\" IS NULL) <> (\"PlaylistId\" IS NULL)"));
        b.Property(x => x.VideoId).HasMaxLength(11);
        b.Property(x => x.PlaylistId).HasMaxLength(64);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.ThumbUrl).HasMaxLength(300);
        b.Property(x => x.SortOrder).HasDefaultValue(0);
        b.HasIndex(x => new { x.OwnerId, x.SortOrder });
    }
}
