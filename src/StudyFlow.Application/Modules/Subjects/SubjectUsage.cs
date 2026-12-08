using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>So lieu theo mon gom tu moi ISubjectUsageSource; mon khong co trong nguon nao thi la 0.</summary>
internal sealed class SubjectUsage
{
    private readonly Dictionary<SubjectUsageKind, Dictionary<Guid, int>> byKind = [];

    private SubjectUsage()
    {
    }

    public static async Task<SubjectUsage> ReadAsync(IEnumerable<ISubjectUsageSource> sources, CancellationToken cancellationToken)
    {
        var usage = new SubjectUsage();

        // Lan luot, khong song song: cac nguon dung chung DbContext cua request.
        foreach (var source in sources)
        {
            var counts = await source.CountBySubjectAsync(cancellationToken);
            if (!usage.byKind.TryGetValue(source.Kind, out var total))
            {
                total = [];
                usage.byKind[source.Kind] = total;
            }

            foreach (var (subjectId, count) in counts)
            {
                total[subjectId] = total.GetValueOrDefault(subjectId) + count;
            }
        }

        return usage;
    }

    public int Tasks(Guid subjectId) => Get(SubjectUsageKind.Tasks, subjectId);

    public int Cards(Guid subjectId) => Get(SubjectUsageKind.Cards, subjectId);

    public int StudyMinutes(Guid subjectId) => Get(SubjectUsageKind.StudyMinutes, subjectId);

    private int Get(SubjectUsageKind kind, Guid subjectId) =>
        byKind.TryGetValue(kind, out var counts) ? counts.GetValueOrDefault(subjectId) : 0;
}
