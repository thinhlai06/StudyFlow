using StudyFlow.Application.Modules.Calendar;
using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Tests.Calendar;

/// <summary>US-36 AC 6 va AC 7: use case GetTodayEvents chon su kien theo mui gio khong gian, tra mon/mau, gioi han 6 dong.</summary>
public sealed class GetTodayEventsTests
{
    private static DateTime Utc(int y, int m, int d, int h, int min) => new(y, m, d, h, min, 0, DateTimeKind.Utc);

    [Fact]
    public async Task HandleAsync_ResolvesSubjectsFormatsLocalTimesAndCapsAtSixItems()
    {
        var mathId = Guid.NewGuid();
        var deletedSubjectId = Guid.NewGuid();
        var events = new List<CalendarEvent>
        {
            CalendarEvent.Create("Cả ngày hôm nay", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true, subjectId: mathId),
            CalendarEvent.Create("Vắt đêm", Utc(2026, 12, 6, 16, 30), Utc(2026, 12, 6, 17, 30), allDay: false, subjectId: deletedSubjectId),
            CalendarEvent.Create("Toán sáng", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 30), allDay: false, subjectId: mathId),
            CalendarEvent.Create("Sự kiện 4", Utc(2026, 12, 7, 3, 0), Utc(2026, 12, 7, 4, 0)),
            CalendarEvent.Create("Sự kiện 5", Utc(2026, 12, 7, 5, 0), Utc(2026, 12, 7, 6, 0)),
            CalendarEvent.Create("Sự kiện 6", Utc(2026, 12, 7, 7, 0), Utc(2026, 12, 7, 8, 0)),
            CalendarEvent.Create("Sự kiện 7", Utc(2026, 12, 7, 9, 0), Utc(2026, 12, 7, 10, 0)),
            CalendarEvent.Create("Sự kiện 8", Utc(2026, 12, 7, 11, 0), Utc(2026, 12, 7, 12, 0)),
            // Ngoai ngay: 00:00 ngay mai va ca ngay hom qua
            CalendarEvent.Create("Ngày mai", Utc(2026, 12, 7, 17, 0), Utc(2026, 12, 7, 18, 0)),
            CalendarEvent.Create("Cả ngày hôm qua", Utc(2026, 12, 6, 0, 0), Utc(2026, 12, 7, 0, 0), allDay: true),
        };

        var useCase = new GetTodayEvents(
            new FakeCalendarRepo(events),
            new FakeSubjectLookup(new Dictionary<Guid, SubjectRef> { [mathId] = new(mathId, "Toán", "#2563EB") }),
            new FakeOwnerSettings("Asia/Ho_Chi_Minh"),
            new FakeClock(Utc(2026, 12, 7, 2, 0)));

        var result = await useCase.HandleAsync(CancellationToken.None);

        Assert.Equal(new DateOnly(2026, 12, 7), result.LearningDate);
        Assert.Equal(8, result.TotalCount);
        Assert.Equal(6, result.Items.Count);
        Assert.Equal(2, result.RemainingCount);

        Assert.Equal("Cả ngày hôm nay", result.Items[0].Title);
        Assert.Equal("Cả ngày", result.Items[0].StartTimeLabel);
        Assert.Equal("Toán", result.Items[0].SubjectName);
        Assert.Equal("#2563EB", result.Items[0].ColorHex);

        Assert.Equal("Vắt đêm", result.Items[1].Title);
        Assert.Equal("23:30", result.Items[1].StartTimeLabel);
        Assert.Null(result.Items[1].SubjectName);
        Assert.Null(result.Items[1].ColorHex);

        Assert.Equal("Toán sáng", result.Items[2].Title);
        Assert.Equal("08:00", result.Items[2].StartTimeLabel);
        Assert.Equal("08:00 đến 09:30", result.Items[2].TimeRangeLabel);
        Assert.Equal("Toán", result.Items[2].SubjectName);
    }

    [Fact]
    public async Task HandleAsync_MarksOnlyOngoingEventWhenOneIsRunning()
    {
        // Now: 08:30 HCM (01:30 UTC) -> "Đang học" (08:00-09:30) is ongoing; "Buổi chiều" (14:00-15:00) is future.
        var events = new List<CalendarEvent>
        {
            CalendarEvent.Create("Cả ngày", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true),
            CalendarEvent.Create("Đã xong", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 7, 0, 45)),
            CalendarEvent.Create("Đang học", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 30)),
            CalendarEvent.Create("Buổi chiều", Utc(2026, 12, 7, 7, 0), Utc(2026, 12, 7, 8, 0)),
        };

        var useCase = new GetTodayEvents(
            new FakeCalendarRepo(events),
            new FakeSubjectLookup(new Dictionary<Guid, SubjectRef>()),
            new FakeOwnerSettings("Asia/Ho_Chi_Minh"),
            new FakeClock(Utc(2026, 12, 7, 1, 30)));

        var result = await useCase.HandleAsync(CancellationToken.None);

        Assert.False(result.Items[0].IsOngoing);
        Assert.False(result.Items[0].IsUpcoming);
        Assert.False(result.Items[1].IsOngoing);
        Assert.False(result.Items[1].IsUpcoming);
        Assert.True(result.Items[2].IsOngoing);
        Assert.False(result.Items[2].IsUpcoming);
        Assert.False(result.Items[3].IsOngoing);
        Assert.False(result.Items[3].IsUpcoming);
    }

    [Fact]
    public async Task HandleAsync_MarksOnlyFirstFutureTimedEventAsUpcomingWhenNoneOngoing()
    {
        // Now: 10:00 HCM (03:00 UTC) -> "Sáng" ended; "Chiều 1" (14:00) is upcoming; "Tối" (19:00) is not highlighted.
        var events = new List<CalendarEvent>
        {
            CalendarEvent.Create("Cả ngày", Utc(2026, 12, 7, 0, 0), Utc(2026, 12, 8, 0, 0), allDay: true),
            CalendarEvent.Create("Sáng", Utc(2026, 12, 7, 1, 0), Utc(2026, 12, 7, 2, 0)),
            CalendarEvent.Create("Chiều 1", Utc(2026, 12, 7, 7, 0), Utc(2026, 12, 7, 8, 0)),
            CalendarEvent.Create("Tối", Utc(2026, 12, 7, 12, 0), Utc(2026, 12, 7, 13, 0)),
        };

        var useCase = new GetTodayEvents(
            new FakeCalendarRepo(events),
            new FakeSubjectLookup(new Dictionary<Guid, SubjectRef>()),
            new FakeOwnerSettings("Asia/Ho_Chi_Minh"),
            new FakeClock(Utc(2026, 12, 7, 3, 0)));

        var result = await useCase.HandleAsync(CancellationToken.None);

        Assert.False(result.Items[0].IsUpcoming);
        Assert.False(result.Items[1].IsUpcoming);
        Assert.True(result.Items[2].IsUpcoming);
        Assert.False(result.Items[2].IsOngoing);
        Assert.False(result.Items[3].IsUpcoming);
    }

    private sealed record FakeClock(DateTime UtcNow) : IClock;

    private sealed class FakeOwnerSettings(string timeZone) : IOwnerSettings
    {
        public Task<OwnerSettingsDto> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new OwnerSettingsDto("Minh", timeZone, 60, 10));

        public Task<OwnerSettingsDto> UpdateAsync(UpdateOwnerSettingsRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class FakeSubjectLookup(IReadOnlyDictionary<Guid, SubjectRef> subjects) : ISubjectLookup
    {
        public Task<bool> ExistsAsync(Guid subjectId, CancellationToken ct) =>
            Task.FromResult(subjects.ContainsKey(subjectId));

        public Task<IReadOnlyDictionary<Guid, SubjectRef>> GetManyAsync(IEnumerable<Guid> ids, CancellationToken ct)
        {
            IReadOnlyDictionary<Guid, SubjectRef> found = ids.Distinct()
                .Where(subjects.ContainsKey)
                .ToDictionary(id => id, id => subjects[id]);
            return Task.FromResult(found);
        }
    }

    private sealed class FakeCalendarRepo(IReadOnlyList<CalendarEvent> allEvents) : ICalendarEventRepository
    {
        public Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(DateTime rangeStartUtc, DateTime rangeEndUtc, CancellationToken cancellationToken)
        {
            IReadOnlyList<CalendarEvent> matched = allEvents
                .Where(e => e.OverlapsRange(rangeStartUtc, rangeEndUtc))
                .ToList();
            return Task.FromResult(matched);
        }

        public Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
