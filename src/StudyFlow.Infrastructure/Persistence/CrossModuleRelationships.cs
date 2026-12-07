using Microsoft.EntityFrameworkCore;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.Modules.Cards;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Domain.Modules.Plans;
using StudyFlow.Domain.Modules.Subjects;
using StudyFlow.Domain.Modules.Tasks;

namespace StudyFlow.Infrastructure.Persistence;

/// <summary>
/// Khoa ngoai giua cac module (SubjectId, PlanId, TaskId). Dat o day, KHONG trong thu muc module, de cau hinh cua
/// mot module khong tham chieu kieu cua module khac (Architecture.Tests). Entity chi giu Guid, khong co navigation.
/// Hanh vi xoa theo docs/data/data-dictionary.md: SET NULL, rieng StudyLogs khong bao gio bi xoa theo (R4).
/// </summary>
internal static class CrossModuleRelationships
{
    public static void Apply(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CalendarEvent>().HasOne<Subject>().WithMany().HasForeignKey(e => e.SubjectId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<CalendarEvent>().HasOne<Plan>().WithMany().HasForeignKey(e => e.PlanId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Plan>().HasOne<Subject>().WithMany().HasForeignKey(e => e.SubjectId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<StudyTask>().HasOne<Subject>().WithMany().HasForeignKey(e => e.SubjectId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<StudyTask>().HasOne<Plan>().WithMany().HasForeignKey(e => e.PlanId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<Deck>().HasOne<Subject>().WithMany().HasForeignKey(e => e.SubjectId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<StudyLog>().HasOne<Subject>().WithMany().HasForeignKey(e => e.SubjectId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.Entity<StudyLog>().HasOne<StudyTask>().WithMany().HasForeignKey(e => e.TaskId).OnDelete(DeleteBehavior.SetNull);
    }
}
