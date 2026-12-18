using StudyFlow.Application.Modules.Calendar;
using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Tests.Calendar;

/// <summary>US-11 AC 3, 5, 6, 11: kiem hop le khoang xem, gan mau/ten mon tu ISubjectLookup, sap xep.</summary>
public sealed class ListCalendarOccurrencesTests
{
    private static readonly DateTime RangeStart = Utc(2026, 12, 1, 0, 0);
    private static readonly DateTime RangeEnd = Utc(2027, 1, 1, 0, 0);

    private static DateTime Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, DateTimeKind.Utc);

    [Fact]
    public async Task HandleAsync_MissingStartOrEnd_ThrowsValidationFailed()
    {
        var useCase = new ListCalendarOccurrences(new FakeCalendarEventRepository(), new FakeSubjectLookup(), new FakeCalendarOwnerSettings());

        var exMissingStart = await Assert.ThrowsAsync<ValidationFailedException>(
            () => useCase.HandleAsync(null, RangeEnd, CancellationToken.None));
        Assert.True(exMissingStart.Errors.ContainsKey("start"));

        var exMissingEnd = await Assert.ThrowsAsync<ValidationFailedException>(
            () => useCase.HandleAsync(RangeStart, null, CancellationToken.None));
        Assert.True(exMissingEnd.Errors.ContainsKey("end"));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public async Task HandleAsync_NonUtcStartOrEnd_ThrowsValidationFailed(DateTimeKind kind)
    {
        var useCase = new ListCalendarOccurrences(new FakeCalendarEventRepository(), new FakeSubjectLookup(), new FakeCalendarOwnerSettings());
        var nonUtc = new DateTime(2026, 12, 1, 0, 0, 0, kind);

        var exStart = await Assert.ThrowsAsync<ValidationFailedException>(
            () => useCase.HandleAsync(nonUtc, RangeEnd, CancellationToken.None));
        Assert.True(exStart.Errors.ContainsKey("start"));

        var exEnd = await Assert.ThrowsAsync<ValidationFailedException>(
            () => useCase.HandleAsync(RangeStart, nonUtc, CancellationToken.None));
        Assert.True(exEnd.Errors.ContainsKey("end"));
    }

    [Fact]
    public async Task HandleAsync_StartEqualsOrAfterEnd_ThrowsValidationFailed()
    {
        var useCase = new ListCalendarOccurrences(new FakeCalendarEventRepository(), new FakeSubjectLookup(), new FakeCalendarOwnerSettings());

        var exEqual = await Assert.ThrowsAsync<ValidationFailedException>(
            () => useCase.HandleAsync(RangeStart, RangeStart, CancellationToken.None));
        Assert.True(exEqual.Errors.ContainsKey("end"));

        var exAfter = await Assert.ThrowsAsync<ValidationFailedException>(
            () => useCase.HandleAsync(RangeEnd, RangeStart, CancellationToken.None));
        Assert.True(exAfter.Errors.ContainsKey("end"));
    }

    [Fact]
    public async Task HandleAsync_RangeLongerThan400Days_ThrowsValidationFailed()
    {
        var useCase = new ListCalendarOccurrences(new FakeCalendarEventRepository(), new FakeSubjectLookup(), new FakeCalendarOwnerSettings());
        var tooLongEnd = RangeStart.AddDays(400).AddSeconds(1);

        var ex = await Assert.ThrowsAsync<ValidationFailedException>(
            () => useCase.HandleAsync(RangeStart, tooLongEnd, CancellationToken.None));
        Assert.True(ex.Errors.ContainsKey("end"));
    }

    [Fact]
    public async Task HandleAsync_RangeExactly400Days_Succeeds()
    {
        var useCase = new ListCalendarOccurrences(new FakeCalendarEventRepository(), new FakeSubjectLookup(), new FakeCalendarOwnerSettings());
        var exactEnd = RangeStart.AddDays(400);

        var result = await useCase.HandleAsync(RangeStart, exactEnd, CancellationToken.None);

        Assert.Empty(result);
    }

    [Fact]
    public async Task HandleAsync_MapsSubjectColorNameNoteAndHandlesMissingSubject()
    {
        var mathId = Guid.NewGuid();
        var deletedSubjectId = Guid.NewGuid();
        var mathEvent = new CalendarEvent("On Toan", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 30), false, mathId, "Chuong 3");
        var orphanEvent = new CalendarEvent("Mon da xoa", Utc(2026, 12, 8, 1, 0), Utc(2026, 12, 8, 2, 0), false, deletedSubjectId, null);
        var noSubjectEvent = new CalendarEvent("Nghi le", Utc(2026, 12, 9, 0, 0), Utc(2026, 12, 10, 0, 0), true);

        var repo = new FakeCalendarEventRepository([mathEvent, orphanEvent, noSubjectEvent]);
        var lookup = new FakeSubjectLookup(new Dictionary<Guid, SubjectRef>
        {
            [mathId] = new(mathId, "Toán", "#2563EB"),
        });
        var useCase = new ListCalendarOccurrences(repo, lookup, new FakeCalendarOwnerSettings());

        var result = await useCase.HandleAsync(RangeStart, RangeEnd, CancellationToken.None);

        Assert.Equal(3, result.Count);

        Assert.Equal(mathEvent.Id, result[0].EventId);
        Assert.Equal("On Toan", result[0].Title);
        Assert.Equal(mathId, result[0].SubjectId);
        Assert.Equal("Toán", result[0].SubjectName);
        Assert.Equal("#2563EB", result[0].ColorHex);
        Assert.Equal("Chuong 3", result[0].Note);
        Assert.False(result[0].Recurring);
        Assert.False(result[0].Overlaps);

        Assert.Equal(orphanEvent.Id, result[1].EventId);
        Assert.Equal(deletedSubjectId, result[1].SubjectId);
        Assert.Null(result[1].SubjectName);
        Assert.Null(result[1].ColorHex);

        Assert.Equal(noSubjectEvent.Id, result[2].EventId);
        Assert.True(result[2].AllDay);
        Assert.Null(result[2].SubjectId);
        Assert.Null(result[2].SubjectName);
        Assert.Null(result[2].ColorHex);
        Assert.Null(result[2].Note);
    }

    [Fact]
    public async Task HandleAsync_SortsByStartUtcThenEventId()
    {
        var sameStart = Utc(2026, 12, 7, 8, 0);
        var later = new CalendarEvent("Sau", Utc(2026, 12, 8, 8, 0), Utc(2026, 12, 8, 9, 0));
        var first = new CalendarEvent("A", sameStart, sameStart.AddHours(1));
        var second = new CalendarEvent("B", sameStart, sameStart.AddHours(2));
        var expectedSameStartOrder = new[] { first, second }.OrderBy(e => e.Id).Select(e => e.Id).ToArray();

        var repo = new FakeCalendarEventRepository([later, second, first]);
        var lookup = new FakeSubjectLookup();
        var useCase = new ListCalendarOccurrences(repo, lookup, new FakeCalendarOwnerSettings());

        var result = await useCase.HandleAsync(RangeStart, RangeEnd, CancellationToken.None);

        Assert.Equal(3, result.Count);
        Assert.Equal(expectedSameStartOrder[0], result[0].EventId);
        Assert.Equal(expectedSameStartOrder[1], result[1].EventId);
        Assert.Equal(later.Id, result[2].EventId);
        Assert.Equal(0, lookup.GetManyCallCount);
    }

    [Fact]
    public async Task Ac6_HandleAsync_MarksOverlappingTimedEvents_AndIgnoresTouchingAndAllDay()
    {
        var ev1 = CalendarEvent.Create("8h-9h", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0));
        var ev2 = CalendarEvent.Create("8h30-10h", Utc(2026, 12, 7, 8, 30), Utc(2026, 12, 7, 10, 0));
        var touching = CalendarEvent.Create("10h-11h", Utc(2026, 12, 7, 10, 0), Utc(2026, 12, 7, 11, 0));
        var allDay = CalendarEvent.Create("Ca ngay", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true);

        var repo = new FakeCalendarEventRepository([ev1, ev2, touching, allDay]);
        var useCase = new ListCalendarOccurrences(repo, new FakeSubjectLookup(), new FakeCalendarOwnerSettings());

        var result = await useCase.HandleAsync(RangeStart, RangeEnd, CancellationToken.None);
        var byId = result.ToDictionary(x => x.EventId);

        Assert.True(byId[ev1.Id].Overlaps);
        Assert.True(byId[ev2.Id].Overlaps);
        Assert.False(byId[touching.Id].Overlaps);
        Assert.False(byId[allDay.Id].Overlaps);
    }

    [Fact]
    public async Task Ac6_HandleAsync_EventOutsideQueriedRange_DoesNotCauseOverlapInsideRange()
    {
        var windowStart = Utc(2026, 12, 7, 9, 0);
        var windowEnd = Utc(2026, 12, 7, 12, 0);
        var outside = CalendarEvent.Create("Ngoai khoang", Utc(2026, 12, 7, 8, 0), Utc(2026, 12, 7, 9, 0));
        var inside = CalendarEvent.Create("Trong khoang", Utc(2026, 12, 7, 9, 0), Utc(2026, 12, 7, 10, 0));

        var repo = new FakeCalendarEventRepository([outside, inside]);
        var useCase = new ListCalendarOccurrences(repo, new FakeSubjectLookup(), new FakeCalendarOwnerSettings());

        var result = await useCase.HandleAsync(windowStart, windowEnd, CancellationToken.None);

        var single = Assert.Single(result);
        Assert.Equal(inside.Id, single.EventId);
        Assert.False(single.Overlaps);
    }

    [Fact]
    public async Task Us14_Ac1_Ac2_Ac4_ExpandsRecurringSeriesInOwnerTimeZone_AndMarksOverlapPerOccurrence()
    {
        var nyZone = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        // Starts before window? No, starts Mon 2026-03-02 09:00 EST (14:00Z), spans DST on 2026-03-08.
        var series = CalendarEvent.Create(
            "Math",
            Utc(2026, 3, 2, 14, 0),
            Utc(2026, 3, 2, 15, 0),
            rrule: "FREQ=WEEKLY;BYDAY=MO;COUNT=3",
            timeZone: nyZone);
        // Single event overlaps only Mon 2026-03-09 09:30-10:30 EDT (13:30-14:30Z).
        var single = CalendarEvent.Create(
            "Meeting",
            Utc(2026, 3, 9, 13, 30),
            Utc(2026, 3, 9, 14, 30));

        var repo = new FakeCalendarEventRepository([series, single]);
        var useCase = new ListCalendarOccurrences(repo, new FakeSubjectLookup(), new FakeCalendarOwnerSettings("America/New_York"));

        var result = await useCase.HandleAsync(Utc(2026, 3, 1, 0, 0), Utc(2026, 4, 1, 0, 0), CancellationToken.None);

        var seriesOccs = result.Where(o => o.EventId == series.Id).ToList();
        Assert.Equal(3, seriesOccs.Count);
        Assert.All(seriesOccs, o =>
        {
            Assert.True(o.Recurring);
            Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=3", o.Rrule);
        });
        Assert.Equal(Utc(2026, 3, 2, 14, 0), seriesOccs[0].StartUtc);
        Assert.Equal(Utc(2026, 3, 9, 13, 0), seriesOccs[1].StartUtc);
        Assert.Equal(Utc(2026, 3, 16, 13, 0), seriesOccs[2].StartUtc);

        Assert.False(seriesOccs[0].Overlaps);
        Assert.True(seriesOccs[1].Overlaps);
        Assert.False(seriesOccs[2].Overlaps);
        Assert.True(result.Single(o => o.EventId == single.Id).Overlaps);
    }

    private sealed class FakeCalendarEventRepository(IReadOnlyList<CalendarEvent>? events = null) : ICalendarEventRepository
    {
        private readonly IReadOnlyList<CalendarEvent> events = events ?? [];

        public Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(
            DateTime rangeStartUtc,
            DateTime rangeEndUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CalendarEvent>>(
                events.Where(e => e.OverlapsRange(rangeStartUtc, rangeEndUtc)
                    || (e.Rrule is not null && e.StartUtc < rangeEndUtc)).ToList());

        public Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(events.FirstOrDefault(e => e.Id == id));

        public Task<int> CountAsync(CancellationToken cancellationToken) =>
            Task.FromResult(events.Count);

        public Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }

    private sealed class FakeSubjectLookup(IReadOnlyDictionary<Guid, SubjectRef>? subjects = null) : ISubjectLookup
    {
        private readonly IReadOnlyDictionary<Guid, SubjectRef> subjects = subjects ?? new Dictionary<Guid, SubjectRef>();

        public int GetManyCallCount { get; private set; }

        public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) =>
            Task.FromResult(subjects.ContainsKey(subjectId));

        public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct)
        {
            GetManyCallCount++;
            var found = new Dictionary<Guid, SubjectRef>();
            foreach (var id in ids.Distinct())
            {
                if (subjects.TryGetValue(id, out var subject))
                {
                    found[id] = subject;
                }
            }

            return Task.FromResult<IReadOnlyDictionary<Guid, SubjectRef>>(found);
        }
    }
}
