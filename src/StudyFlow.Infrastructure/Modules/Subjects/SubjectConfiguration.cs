using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Infrastructure.Modules.Subjects;

internal sealed class SubjectConfiguration : IEntityTypeConfiguration<Subject>
{
    public void Configure(EntityTypeBuilder<Subject> b)
    {
        b.ToTable("Subjects", t => t.HasCheckConstraint("CK_Subjects_ColorHex", "\"ColorHex\" ~ '^#[0-9A-Fa-f]{6}$'"));
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.ColorHex).HasColumnType("char(7)").IsRequired();
        b.HasIndex(x => new { x.OwnerId, x.Name }).IsUnique();
    }
}
