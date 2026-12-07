using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Infrastructure.Modules.Focus;

internal sealed class StudyLogConfiguration : IEntityTypeConfiguration<StudyLog>
{
    public void Configure(EntityTypeBuilder<StudyLog> b)
    {
        b.ToTable("StudyLogs", t => t.HasCheckConstraint("CK_StudyLogs_Minutes", "\"Minutes\" BETWEEN 1 AND 240"));
        b.Property(x => x.SessionKey).HasMaxLength(100).IsRequired();
        b.HasIndex(x => new { x.OwnerId, x.SessionKey }).IsUnique();
        b.HasIndex(x => new { x.OwnerId, x.EndedAtUtc });
    }
}
