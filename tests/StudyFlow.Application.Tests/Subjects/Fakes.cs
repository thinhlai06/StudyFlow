using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Subjects;

namespace StudyFlow.Application.Tests.Subjects;

internal sealed class FakeSubjectRepository : ISubjectRepository
{
    private readonly List<Subject> store = [];

    public IReadOnlyList<Subject> All => store;

    public int WriteCount { get; private set; }

    /// <summary>Gia lap chi muc UNIQUE o DB: ten giong tung ky tu thi loi 409 (lop an toan khi hai request chay cung luc).</summary>
    public bool EnforceExactUniqueIndex { get; set; } = true;

    public Subject Seed(string name, string color = "#2563EB")
    {
        var subject = new Subject(name, color);
        store.Add(subject);
        return subject;
    }

    public Task<IReadOnlyList<Subject>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Subject>>(store.ToList());

    public Task<Subject?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(store.FirstOrDefault(s => s.Id == id));

    public Task AddAsync(Subject subject, CancellationToken cancellationToken)
    {
        if (EnforceExactUniqueIndex && store.Any(s => string.Equals(s.Name, subject.Name, StringComparison.Ordinal)))
        {
            throw new ConflictException("Môn này đã có.");
        }

        WriteCount++;
        store.Add(subject);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Subject subject, CancellationToken cancellationToken)
    {
        WriteCount++;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Subject subject, CancellationToken cancellationToken)
    {
        WriteCount++;
        store.Remove(subject);
        return Task.CompletedTask;
    }
}

internal sealed class FakeUsageSource(SubjectUsageKind kind, params (Guid Id, int Count)[] counts) : ISubjectUsageSource
{
    public SubjectUsageKind Kind { get; } = kind;

    public Task<IReadOnlyDictionary<Guid, int>> CountBySubjectAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(counts.ToDictionary(c => c.Id, c => c.Count));
}
