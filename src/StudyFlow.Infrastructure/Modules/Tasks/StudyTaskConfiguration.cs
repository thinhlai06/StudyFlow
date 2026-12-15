using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Infrastructure.Modules.Tasks;

internal sealed class StudyTaskConfiguration : IEntityTypeConfiguration<StudyTask>
{
    public void Configure(EntityTypeBuilder<StudyTask> b)
    {
        b.ToTable("StudyTasks");
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Note).HasMaxLength(2000);
        b.Property(x => x.Priority).HasDefaultValue(TaskPriority.Normal).HasSentinel(TaskPriority.Normal);
        b.Property(x => x.SortOrder).HasDefaultValue(0);
        b.HasOne<TaskList>().WithMany().HasForeignKey(x => x.ListId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => new { x.OwnerId, x.ListId, x.SortOrder });
        b.HasIndex(x => new { x.OwnerId, x.DueAt });
        b.HasIndex(x => new { x.OwnerId, x.PlanId });
    }
}
