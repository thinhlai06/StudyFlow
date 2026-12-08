using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Application.Modules.Subjects;

/// <summary>
/// Kho luu mon hoc, rieng cua module (khong nam o Ports). Cac phuong thuc ghi tu luu va dich loi trung chi muc
/// (UNIQUE OwnerId, Name) thanh ConflictException de Application khong phai biet EF hay PostgreSQL.
/// </summary>
public interface ISubjectRepository
{
    /// <summary>Thong bao cua ConflictException khi trung ten, dung chung cho kiem tra o Application va loi chi muc o DB.</summary>
    public const string DuplicateNameMessage = "Môn này đã có.";

    Task<IReadOnlyList<Subject>> ListAsync(CancellationToken cancellationToken);

    Task<Subject?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(Subject subject, CancellationToken cancellationToken);

    Task UpdateAsync(Subject subject, CancellationToken cancellationToken);

    Task DeleteAsync(Subject subject, CancellationToken cancellationToken);
}
