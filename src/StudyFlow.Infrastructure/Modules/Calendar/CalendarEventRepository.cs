using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Calendar;

/// <summary>Doc va ghi bang CalendarEvents. Global Query Filter lo viec loc theo chu so huu (R1).</summary>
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
                && (e.Rrule != null
                    || e.EndUtc > rangeStartUtc
                    || (e.StartUtc == e.EndUtc && e.StartUtc >= rangeStartUtc)))
            .OrderBy(e => e.StartUtc)
            .ThenBy(e => e.Id)
            .Take(MaxOccurrences)
            .ToListAsync(cancellationToken);

    public async Task<CalendarEvent?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<CalendarEvent>().FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<int> CountAsync(CancellationToken cancellationToken) =>
        await db.Set<CalendarEvent>().CountAsync(cancellationToken);

    public async Task AddAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken)
    {
        db.Set<CalendarEvent>().Add(calendarEvent);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task UpdateAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken) =>
        db.SaveChangesAsync(cancellationToken);

    public async Task DeleteAsync(CalendarEvent calendarEvent, CancellationToken cancellationToken)
    {
        db.Set<CalendarEvent>().Remove(calendarEvent);
        await db.SaveChangesAsync(cancellationToken);
    }
}
