using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Modules.Calendar.Ports;

/// <summary>Kho doc su kien lich trong khong gian hien tai (Global Query Filter loc theo OwnerId).</summary>
public interface ICalendarEventRepository
{
    /// <summary>Tra cac su kien thuoc khoang [rangeStartUtc, rangeEndUtc), sap theo StartUtc roi Id.</summary>
    Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(
        DateTime rangeStartUtc,
        DateTime rangeEndUtc,
        CancellationToken cancellationToken);
}
