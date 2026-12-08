using Microsoft.EntityFrameworkCore;
using Npgsql;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects;
using StudyFlow.Domain.Modules.Subjects;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Subjects;

/// <summary>
/// Doc va ghi bang Subjects. Global Query Filter lo viec loc theo chu so huu (R1). Moi phuong thuc ghi tu luu va dich loi trung
/// chi muc UNIQUE (OwnerId, Name) (PostgreSQL SQLSTATE 23505) thanh ConflictException de Application khong phai biet EF hay Npgsql.
/// </summary>
internal sealed class SubjectRepository(AppDbContext db) : ISubjectRepository
{
    private const string UniqueViolation = PostgresErrorCodes.UniqueViolation;

    public async Task<IReadOnlyList<Subject>> ListAsync(CancellationToken cancellationToken) =>
        await db.Set<Subject>().AsNoTracking().ToListAsync(cancellationToken);

    public async Task<Subject?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<Subject>().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task AddAsync(Subject subject, CancellationToken cancellationToken)
    {
        db.Set<Subject>().Add(subject);
        await SaveAsync(cancellationToken);
    }

    public Task UpdateAsync(Subject subject, CancellationToken cancellationToken) => SaveAsync(cancellationToken);

    public async Task DeleteAsync(Subject subject, CancellationToken cancellationToken)
    {
        db.Set<Subject>().Remove(subject);
        await SaveAsync(cancellationToken);
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: UniqueViolation })
        {
            throw new ConflictException(ISubjectRepository.DuplicateNameMessage);
        }
    }
}
