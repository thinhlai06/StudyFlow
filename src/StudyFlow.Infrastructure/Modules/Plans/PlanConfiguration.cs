using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Plans;

namespace StudyFlow.Infrastructure.Modules.Plans;

internal sealed class PlanConfiguration : IEntityTypeConfiguration<Plan>
{
    public void Configure(EntityTypeBuilder<Plan> b)
    {
        b.ToTable("Plans", t =>
        {
            t.HasCheckConstraint("CK_Plans_EndAfterStart", "\"EndDate\" >= \"StartDate\"");
            t.HasCheckConstraint("CK_Plans_ColorHex", "\"ColorHex\" ~ '^#[0-9A-Fa-f]{6}$'");
        });
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Goal).HasMaxLength(500);
        b.Property(x => x.ColorHex).HasColumnType("char(7)").IsRequired();
        b.HasIndex(x => new { x.OwnerId, x.EndDate });
    }
}
