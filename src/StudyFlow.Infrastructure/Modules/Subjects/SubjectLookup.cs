using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Subjects;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Subjects;

/// <summary>ISubjectLookup tren AppDbContext: Global Query Filter chi cho thay mon cua khong gian hien tai (R1).</summary>
internal sealed class SubjectLookup(AppDbContext db) : ISubjectLookup
{
    public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) =>
        db.Set<Subject>().AnyAsync(s => s.Id == subjectId, ct);

    public async Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(ids);

        var wanted = ids.Distinct().ToList();
        if (wanted.Count == 0)
        {
            return new Dictionary<Guid, SubjectRef>();
        }

        return await db.Set<Subject>()
            .AsNoTracking()
            .Where(s => wanted.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => new SubjectRef(s.Id, s.Name, s.ColorHex), ct);
    }
}
