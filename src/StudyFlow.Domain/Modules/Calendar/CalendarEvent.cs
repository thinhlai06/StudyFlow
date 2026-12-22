using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Domain.Modules.Calendar;

public sealed class CalendarEvent : BaseEntity
{
    public const int TitleMaxLength = 200;

    public const int NoteMaxLength = 2000;

    public const int RruleMaxLength = WeeklyRrule.MaxLength;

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

    /// <summary>Tao su kien moi voi day du bat bien (US-12a, US-14).</summary>
    public static CalendarEvent Create(
        string title,
        DateTime startUtc,
        DateTime endUtc,
        bool allDay = false,
        Guid? subjectId = null,
        string? note = null,
        string? rrule = null,
        TimeZoneInfo? timeZone = null)
    {
        var ev = new CalendarEvent();
        ev.Update(title, startUtc, endUtc, allDay, subjectId, note, rrule, timeZone);
        return ev;
    }

    /// <summary>Cap nhat toan bo noi dung su kien, kiem bat bien truoc khi gan (US-12a, US-14).</summary>
    public void Update(
        string title,
        DateTime startUtc,
        DateTime endUtc,
        bool allDay,
        Guid? subjectId,
        string? note,
        string? rrule = null,
        TimeZoneInfo? timeZone = null)
    {
        var titleError = NormalizeTitle(title, out var normalizedTitle);
        if (titleError is not null)
        {
            throw new ArgumentException(titleError, nameof(title));
        }

        var noteError = NormalizeNote(note, out var normalizedNote);
        if (noteError is not null)
        {
            throw new ArgumentException(noteError, nameof(note));
        }

        var (startError, endError) = ValidateTimeRange(startUtc, endUtc, allDay);
        if (startError is not null)
        {
            throw new ArgumentException(startError, nameof(startUtc));
        }

        if (endError is not null)
        {
            throw new ArgumentException(endError, nameof(endUtc));
        }

        var rruleError = WeeklyRrule.NormalizeAndValidate(rrule, startUtc, allDay, timeZone, out var normalizedRrule);
        if (rruleError is not null)
        {
            throw new ArgumentException(rruleError, nameof(rrule));
        }

        Title = normalizedTitle;
        StartUtc = startUtc;
        EndUtc = endUtc;
        AllDay = allDay;
        SubjectId = subjectId;
        Note = normalizedNote;
        Rrule = normalizedRrule;
    }

    /// <summary>Cat khoang trang hai dau, cam ky tu dieu khien/NUL, toi da 200 ky tu.</summary>
    public static string? NormalizeTitle(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return "Tiêu đề không được để trống.";
        }

        var trimmed = input.Trim();
        if (trimmed.Any(char.IsControl))
        {
            return "Tiêu đề chứa ký tự không hợp lệ.";
        }

        if (trimmed.Length > TitleMaxLength)
        {
            return $"Tiêu đề tối đa {TitleMaxLength} ký tự.";
        }

        normalized = trimmed;
        return null;
    }

    /// <summary>Cat khoang trang hai dau; rong thi tra null; cho phep xuong dong nhung cam NUL va ky tu dieu khien khac.</summary>
    public static string? NormalizeNote(string? input, out string? normalized)
    {
        normalized = null;
        if (input is null)
        {
            return null;
        }

        var trimmed = input.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed.Any(ch => char.IsControl(ch) && ch is not ('\r' or '\n')))
        {
            return "Ghi chú chứa ký tự không hợp lệ.";
        }

        if (trimmed.Length > NoteMaxLength)
        {
            return $"Ghi chú tối đa 2.000 ký tự.";
        }

        normalized = trimmed;
        return null;
    }

    /// <summary>Kiem thu tu thoi gian va quy uoc ca ngay (00:00:00 UTC, it nhat 1 ngay).</summary>
    public static (string? StartError, string? EndError) ValidateTimeRange(DateTime startUtc, DateTime endUtc, bool allDay)
    {
        string? startError = null;
        string? endError = null;

        if (startUtc.Kind != DateTimeKind.Utc)
        {
            startError = "Thời gian bắt đầu phải là UTC.";
        }

        if (endUtc.Kind != DateTimeKind.Utc)
        {
            endError = "Thời gian kết thúc phải là UTC.";
        }

        if (startError is not null || endError is not null)
        {
            return (startError, endError);
        }

        if (allDay)
        {
            if (startUtc.TimeOfDay != TimeSpan.Zero)
            {
                startError = "Sự kiện cả ngày phải bắt đầu lúc 00:00 UTC.";
            }

            if (endUtc.TimeOfDay != TimeSpan.Zero)
            {
                endError = "Sự kiện cả ngày phải kết thúc lúc 00:00 UTC.";
            }

            if (startError is null && endError is null && endUtc < startUtc.AddDays(1))
            {
                endError = "Ngày kết thúc phải sau ngày bắt đầu ít nhất 1 ngày.";
            }

            return (startError, endError);
        }

        if (endUtc <= startUtc)
        {
            endError = "Giờ kết thúc phải sau giờ bắt đầu.";
        }

        return (startError, endError);
    }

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

    /// <summary>
    /// Hai su kien co gio trung nhau khi a.StartUtc &lt; b.EndUtc va b.StartUtc &lt; a.EndUtc (US-12b).
    /// Cham mep, su kien ca ngay va cung Id khong tinh la trung.
    /// </summary>
    public bool OverlapsWith(CalendarEvent other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Id == other.Id || AllDay || other.AllDay)
        {
            return false;
        }

        return StartUtc < other.EndUtc && other.StartUtc < EndUtc;
    }

    /// <summary>
    /// Tim tap Id cac su kien co gio bi trung voi it nhat mot su kien co gio khac trong danh sach (US-12b).
    /// </summary>
    public static IReadOnlySet<Guid> FindOverlappingIds(IEnumerable<CalendarEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        var timed = events
            .Where(e => !e.AllDay)
            .OrderBy(e => e.StartUtc)
            .ThenByDescending(e => e.EndUtc)
            .ThenBy(e => e.Id)
            .ToList();

        var overlapping = new HashSet<Guid>();
        CalendarEvent? maxEndEvent = null;

        foreach (var current in timed)
        {
            if (maxEndEvent is not null && current.OverlapsWith(maxEndEvent))
            {
                overlapping.Add(maxEndEvent.Id);
                overlapping.Add(current.Id);
            }

            if (maxEndEvent is null || current.EndUtc > maxEndEvent.EndUtc)
            {
                maxEndEvent = current;
            }
        }

        return overlapping;
    }

    /// <summary>
    /// US-36 AC 6: su kien ca ngay (ngay troi noi 00:00 UTC) chua <paramref name="day"/>;
    /// su kien co gio giao voi khoang UTC nua mo cua ngay hoc theo <paramref name="timeZone"/>.
    /// </summary>
    public bool IsOnLearningDay(LearningDay day, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        if (AllDay)
        {
            var startDate = DateOnly.FromDateTime(StartUtc);
            var endDate = DateOnly.FromDateTime(EndUtc);
            return startDate <= day.Date && (day.Date < endDate || (startDate == endDate && startDate == day.Date));
        }

        var dayStartUtc = day.StartUtc(timeZone);
        var dayEndUtc = new LearningDay(day.Date.AddDays(1)).StartUtc(timeZone);
        return OverlapsRange(dayStartUtc, dayEndUtc);
    }

    /// <summary>US-36 AC 6: loc su kien thuoc ngay hoc va sap xep (ca ngay truoc, con lai theo gio bat dau).</summary>
    public static IReadOnlyList<CalendarEvent> SelectForLearningDay(
        IEnumerable<CalendarEvent> events,
        LearningDay day,
        TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(events);
        ArgumentNullException.ThrowIfNull(timeZone);

        return events
            .Where(e => e.IsOnLearningDay(day, timeZone))
            .OrderByDescending(e => e.AllDay)
            .ThenBy(e => e.StartUtc)
            .ThenBy(e => e.EndUtc)
            .ThenBy(e => e.Id)
            .ToList();
    }
}
