using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Infrastructure.Modules.Tasks;

internal sealed class TaskListConfiguration : IEntityTypeConfiguration<TaskList>
{
    public void Configure(EntityTypeBuilder<TaskList> b)
    {
        b.ToTable("TaskLists", t => t.HasCheckConstraint("CK_TaskLists_ColorHex", "\"ColorHex\" ~ '^#[0-9A-Fa-f]{6}$'"));
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.ColorHex).HasColumnType("char(7)").IsRequired();
        b.Property(x => x.SortOrder).HasDefaultValue(0);
        b.HasIndex(x => new { x.OwnerId, x.SortOrder });
    }
}
