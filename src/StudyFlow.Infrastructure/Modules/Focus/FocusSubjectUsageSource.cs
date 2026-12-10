using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Focus;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Focus;

internal sealed class FocusSubjectUsageSource(AppDbContext db) : ISubjectUsageSource
{
    public SubjectUsageKind Kind => SubjectUsageKind.StudyMinutes;

    public async Task<IReadOnlyDictionary<Guid, int>> CountBySubjectAsync(CancellationToken ct) =>
        await db.Set<StudyLog>().AsNoTracking()
            .Where(log => log.SubjectId.HasValue)
            .GroupBy(log => log.SubjectId!.Value)
            .Select(group => new { SubjectId = group.Key, Minutes = group.Sum(log => (int)log.Minutes) })
            .ToDictionaryAsync(group => group.SubjectId, group => group.Minutes, ct);
}
