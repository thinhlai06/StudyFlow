using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Modules.Calendar.Ports;

/// <summary>Kho doc va ghi su kien lich trong khong gian hien tai (Global Query Filter loc theo OwnerId).</summary>
public interface ICalendarEventRepository
{
    /// <summary>Tra cac su kien thuong thuoc khoang [rangeStartUtc, rangeEndUtc) cong them cac su kien lap (Rrule != null) co StartUtc &lt; rangeEndUtc, sap theo StartUtc roi Id.</summary>
    Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(
        DateTime rangeStartUtc,
        DateTime rangeEndUtc,
        CancellationToken cancellationToken);

    Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken);

    Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken);

    Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken);
}
