using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Tests.Calendar;

internal sealed class FakeCalendarEventRepo : ICalendarEventRepository
{
    public List<CalendarEvent> Items { get; } = [];

    public int? CountOverride { get; set; }

    public int AddCalls { get; private set; }

    public int UpdateCalls { get; private set; }

    public int DeleteCalls { get; private set; }

    public Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(
        DateTime rangeStartUtc,
        DateTime rangeEndUtc,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<CalendarEvent>>(
            Items.Where(e => e.OverlapsRange(rangeStartUtc, rangeEndUtc)
                || (e.Rrule is not null && e.StartUtc < rangeEndUtc)).ToList());

    public Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(e => e.Id == id));

    public Task<int> CountAsync(CancellationToken cancellationToken) =>
        Task.FromResult(CountOverride ?? Items.Count);

    public Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken)
    {
        AddCalls++;
        Items.Add(calendarEvent);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken)
    {
        UpdateCalls++;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken)
    {
        DeleteCalls++;
        Items.Remove(calendarEvent);
        return Task.CompletedTask;
    }
}

internal sealed class FakeCalendarSubjectLookup(params Guid[] existingIds) : ISubjectLookup
{
    private readonly HashSet<Guid> ids = [.. existingIds];

    public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) =>
        Task.FromResult(ids.Contains(subjectId));

    public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> requestedIds, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, SubjectRef>>(new Dictionary<Guid, SubjectRef>());
}

internal sealed class FakeCalendarOwnerSettings(string timeZone = "Asia/Ho_Chi_Minh") : IOwnerSettings
{
    public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new OwnerSettingsDto("Minh", timeZone, 60, 10));

    public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
