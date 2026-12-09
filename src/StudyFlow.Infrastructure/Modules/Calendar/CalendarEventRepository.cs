using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Calendar;

/// <summary>Doc bang CalendarEvents trong khoang xem. Global Query Filter lo viec loc theo chu so huu (R1).</summary>
internal sealed class CalendarEventRepository(AppDbContext db) : ICalendarEventRepository
{
    private const int MaxOccurrences = 2000;

    public async Task<IReadOnlyList<CalendarEvent>> ListInRangeAsync(
        DateTime rangeStartUtc,
        DateTime rangeEndUtc,
        CancellationToken cancellationToken) =>
        await db.Set<CalendarEvent>()
            .AsNoTracking()
            .Where(e => e.StartUtc < rangeEndUtc
                && (e.EndUtc > rangeStartUtc || (e.StartUtc == e.EndUtc && e.StartUtc >= rangeStartUtc)))
            .OrderBy(e => e.StartUtc)
            .ThenBy(e => e.Id)
            .Take(MaxOccurrences)
            .ToListAsync(cancellationToken);
}
