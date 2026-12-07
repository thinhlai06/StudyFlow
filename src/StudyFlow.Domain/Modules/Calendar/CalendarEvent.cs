using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Calendar;

public sealed class CalendarEvent : BaseEntity
{
    private CalendarEvent()
    {
    }

    public CalendarEvent(string title, DateTime startUtc, DateTime endUtc, bool allDay = false)
    {
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        AllDay = allDay;
    }

    public string Title { get; private set; } = string.Empty;

    public DateTime StartUtc { get; private set; }

    public DateTime EndUtc { get; private set; }

    public bool AllDay { get; private set; }

    public Guid? SubjectId { get; private set; }

    public Guid? PlanId { get; private set; }

    /// <summary>Dang rut gon FREQ=WEEKLY;BYDAY=...;UNTIL=... (R8). Null la khong lap.</summary>
    public string? Rrule { get; private set; }

    public string? Note { get; private set; }
}
