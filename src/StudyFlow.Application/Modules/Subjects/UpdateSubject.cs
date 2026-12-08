using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>Sua ten, mau (AC 3, 5). Giu nguyen ten cua chinh no (ke ca doi hoa thuong) khong bi coi la trung.</summary>
public sealed class UpdateSubject(ISubjectRepository subjects, IEnumerable<ISubjectUsageSource> usageSources)
{
    public async Task<SubjectDto> HandleAsync(Guid id, SubjectInput input, CancellationToken cancellationToken)
    {
        var (name, color) = SubjectRules.Validate(input);

        var subject = await subjects.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy môn học.");
        SubjectRules.EnsureNameIsFree(await subjects.ListAsync(cancellationToken), name, exceptId: subject.Id);

        subject.Rename(name);
        subject.ChangeColor(color);
        await subjects.UpdateAsync(subject, cancellationToken);

        return SubjectDto.From(subject, await SubjectUsage.ReadAsync(usageSources, cancellationToken));
    }
}
