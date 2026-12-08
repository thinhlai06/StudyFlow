using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>Xem mot mon. Khong co, hoac thuoc khong gian khac (Global Query Filter), thi NotFound.</summary>
public sealed class GetSubject(ISubjectRepository subjects, IEnumerable<ISubjectUsageSource> usageSources)
{
    public async Task<SubjectDto> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var subject = await subjects.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy môn học.");

        return SubjectDto.From(subject, await SubjectUsage.ReadAsync(usageSources, cancellationToken));
    }
}
