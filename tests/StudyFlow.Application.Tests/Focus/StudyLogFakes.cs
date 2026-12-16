using StudyFlow.Application.Modules.Focus;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Application.Modules.Tasks.Ports;
using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Application.Tests.Focus;

internal sealed record FakeStudyLogClock(DateTime UtcNow) : IClock;

internal sealed class FakeStudyLogTaskLookup(params Guid[] ids) : ITaskLookup
{
    public Task<bool> ExistsAsync(Guid taskId, CancellationToken ct) => Task.FromResult(ids.Contains(taskId));
}

internal sealed class FakeStudyLogOwnerSettings(string timeZone) : IOwnerSettings
{
    public int ReadCount { get; private set; }

    public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken)
    {
        ReadCount++;
        return Task.FromResult(new OwnerSettingsDto(null, timeZone, 60, 15));
    }

    public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}

internal sealed class FakeStudyLogSubjectLookup(params Guid[] existingSubjects) : ISubjectLookup
{
    public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) =>
        Task.FromResult(existingSubjects.Contains(subjectId));

    public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct) =>
        throw new NotSupportedException();
}

internal sealed class FakeStudyLogRepository(params StudyLogSample[] samples) : IStudyLogRepository
{
    private readonly Dictionary<string, StudyLog> entries = new(StringComparer.Ordinal);

    public IReadOnlyCollection<StudyLog> Entries => entries.Values;

    public int AddAttempts { get; private set; }

    public List<(DateTime StartUtc, DateTime? EndUtcExclusive)> RequestedRanges { get; } = [];

    public Task<(StudyLog Entry, bool Created)> AddOnceAsync(StudyLog entry, CancellationToken cancellationToken)
    {
        AddAttempts++;
        return Task.FromResult(entries.TryAdd(entry.SessionKey, entry)
            ? (entry, true)
            : (entries[entry.SessionKey], false));
    }

    public Task<IReadOnlyList<StudyLogSample>> ListAsync(
        DateTime startUtc, DateTime? endUtcExclusive, CancellationToken cancellationToken)
    {
        RequestedRanges.Add((startUtc, endUtcExclusive));
        return Task.FromResult<IReadOnlyList<StudyLogSample>>(samples
            .Where(sample => sample.EndedAtUtc >= startUtc
                && (!endUtcExclusive.HasValue || sample.EndedAtUtc < endUtcExclusive.Value))
            .ToArray());
    }
}
