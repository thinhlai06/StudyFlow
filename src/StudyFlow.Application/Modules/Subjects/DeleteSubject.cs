using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>
/// Xoa mon (AC 8). Khoa ngoai SubjectId o cac bang khac la SET NULL nen su kien, Plan, viec, bo the va StudyLog con nguyen
/// voi SubjectId rong; StudyLog khong bao gio bi xoa theo (R4).
/// </summary>
public sealed class DeleteSubject(ISubjectRepository subjects)
{
    public async Task HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var subject = await subjects.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException("Không tìm thấy môn học.");

        await subjects.DeleteAsync(subject, cancellationToken);
    }
}
