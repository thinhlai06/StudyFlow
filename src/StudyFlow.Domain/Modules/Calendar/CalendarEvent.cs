using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Calendar;

public sealed class CalendarEvent : BaseEntity
{
    private CalendarEvent()
    {
    }

    public CalendarEvent(
        string title,
        DateTime startUtc,
        DateTime endUtc,
        bool allDay = false,
        Guid? subjectId = null,
        string? note = null)
    {
        Title = title;
        StartUtc = startUtc;
        EndUtc = endUtc;
        AllDay = allDay;
        SubjectId = subjectId;
        Note = note;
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

    /// <summary>Su kien [StartUtc, EndUtc) thuoc khoang xem [rangeStartUtc, rangeEndUtc) (US-11).</summary>
    public bool OverlapsRange(DateTime rangeStartUtc, DateTime rangeEndUtc)
    {
        if (rangeStartUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("rangeStartUtc must be UTC.", nameof(rangeStartUtc));
        }

        if (rangeEndUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("rangeEndUtc must be UTC.", nameof(rangeEndUtc));
        }

        if (rangeStartUtc >= rangeEndUtc)
        {
            throw new ArgumentException("rangeStartUtc must be earlier than rangeEndUtc.", nameof(rangeStartUtc));
        }

        return StartUtc < rangeEndUtc
            && (EndUtc > rangeStartUtc || (StartUtc == EndUtc && StartUtc >= rangeStartUtc));
    }
}
