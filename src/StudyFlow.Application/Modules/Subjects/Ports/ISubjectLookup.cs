namespace StudyFlow.Application.Modules.Subjects.Ports;

/// <summary>Tra cuu mon trong khong gian hien tai (Global Query Filter da loc theo chu so huu). Chu ky chot o docs/specs/US-04-subjects.md.</summary>
public interface ISubjectLookup
{
    /// <summary>Dung de kiem SubjectId do client gui: khoa ngoai chi kiem ton tai, khong kiem chu so huu (R1).</summary>
    Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct);

    /// <summary>Tra cac mon co trong danh sach id; id khong co (hoac cua khong gian khac) thi vang mat trong ket qua.</summary>
    Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct);
}
