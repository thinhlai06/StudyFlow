using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>Liet ke mon cua khong gian, sap theo ten vi-VN, kem so viec, the, phut hoc gom tu cac ISubjectUsageSource (thieu nguon thi 0).</summary>
public sealed class ListSubjects(ISubjectRepository subjects, IEnumerable<ISubjectUsageSource> usageSources)
{
    public async Task<IReadOnlyList<SubjectDto>> HandleAsync(CancellationToken cancellationToken)
    {
        var all = await subjects.ListAsync(cancellationToken);
        var usage = await SubjectUsage.ReadAsync(usageSources, cancellationToken);

        return all
            .OrderBy(s => s.Name, SubjectRules.NameOrder)
            .Select(s => SubjectDto.From(s, usage))
            .ToList();
    }
}
