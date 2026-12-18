using System.Globalization;
using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;
using StudyFlow.Domain.SharedKernel;

namespace StudyFlow.Application.Modules.Calendar;

public sealed record TodayEventItemDto(
    Guid EventId,
    string Title,
    bool AllDay,
    string StartTimeLabel,
    string TimeRangeLabel,
    string? SubjectName,
    string? ColorHex,
    bool IsUpcoming = false,
    bool IsOngoing = false,
    bool Recurring = false);

public sealed record TodayEventsDto(
    DateOnly LearningDate,
    IReadOnlyList<TodayEventItemDto> Items,
    int TotalCount,
    int RemainingCount);

/// <summary>US-36 AC 6, 7: lay danh sach su kien cho widget TodayEvents theo mui gio khong gian, toi da 6 dong.</summary>
public sealed class GetTodayEvents(
    ICalendarEventRepository repository,
    ISubjectLookup subjectLookup,
    IOwnerSettings ownerSettings,
    IClock clock)
{
    public const int MaxVisibleItems = 6;

    public async Task<TodayEventsDto> HandleAsync(CancellationToken cancellationToken)
    {
        var settings = await ownerSettings.GetAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        var today = LearningDay.From(clock.UtcNow, zone);

        var dayStartUtc = today.StartUtc(zone);
        var dayEndUtc = new LearningDay(today.Date.AddDays(1)).StartUtc(zone);
        var floatingStartUtc = DateTime.SpecifyKind(today.Date.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var floatingEndUtc = floatingStartUtc.AddDays(1);

        var queryStartUtc = dayStartUtc < floatingStartUtc ? dayStartUtc : floatingStartUtc;
        var queryEndUtc = dayEndUtc > floatingEndUtc ? dayEndUtc : floatingEndUtc;

        var candidates = await repository.ListInRangeAsync(queryStartUtc, queryEndUtc, cancellationToken);
        var expanded = candidates.SelectMany(e => WeeklyRrule.Expand(e, queryStartUtc, queryEndUtc, zone));
        var matched = CalendarOccurrence.SelectForLearningDay(expanded, today, zone);
        if (matched.Count == 0)
        {
            return new TodayEventsDto(today.Date, [], 0, 0);
        }

        var visible = matched.Take(MaxVisibleItems).ToList();
        var subjectIds = visible
            .Where(o => o.Source.SubjectId.HasValue)
            .Select(o => o.Source.SubjectId!.Value)
            .Distinct()
            .ToArray();

        IReadOnlyDictionary<Guid, SubjectRef> subjects = subjectIds.Length > 0
            ? await subjectLookup.GetManyAsync(subjectIds, cancellationToken)
            : new Dictionary<Guid, SubjectRef>();

        var nowUtc = clock.UtcNow;
        var ongoingIndex = visible.FindIndex(o => !o.Source.AllDay && o.StartUtc <= nowUtc && o.EndUtc > nowUtc);
        var upcomingIndex = ongoingIndex < 0
            ? visible.FindIndex(o => !o.Source.AllDay && o.StartUtc > nowUtc)
            : -1;

        var items = new List<TodayEventItemDto>(visible.Count);
        for (var i = 0; i < visible.Count; i++)
        {
            var occ = visible[i];
            var ev = occ.Source;
            SubjectRef? subject = ev.SubjectId.HasValue && subjects.TryGetValue(ev.SubjectId.Value, out var found)
                ? found
                : null;

            var (startLabel, rangeLabel) = FormatTimeLabels(occ.StartUtc, occ.EndUtc, ev.AllDay, today.Date, zone);
            items.Add(new TodayEventItemDto(
                ev.Id,
                ev.Title,
                ev.AllDay,
                startLabel,
                rangeLabel,
                subject?.Name,
                subject?.ColorHex,
                IsUpcoming: upcomingIndex == i,
                IsOngoing: ongoingIndex == i,
                Recurring: occ.Recurring));
        }

        return new TodayEventsDto(
            today.Date,
            items,
            matched.Count,
            Math.Max(0, matched.Count - MaxVisibleItems));
    }

    private static (string StartLabel, string RangeLabel) FormatTimeLabels(
        DateTime startUtc,
        DateTime endUtc,
        bool allDay,
        DateOnly todayDate,
        TimeZoneInfo zone)
    {
        if (allDay)
        {
            return ("Cả ngày", "Cả ngày");
        }

        var startLocal = TimeZoneInfo.ConvertTimeFromUtc(startUtc, zone);
        var endLocal = TimeZoneInfo.ConvertTimeFromUtc(endUtc, zone);
        var startTime = startLocal.ToString("HH:mm", CultureInfo.InvariantCulture);
        var endTime = endLocal.ToString("HH:mm", CultureInfo.InvariantCulture);

        var startDate = DateOnly.FromDateTime(startLocal);
        var endDate = DateOnly.FromDateTime(endLocal);

        var startPart = startDate == todayDate
            ? startTime
            : $"{startTime} ({startDate.ToString("dd/MM", CultureInfo.InvariantCulture)})";
        var endPart = endDate == todayDate
            ? endTime
            : $"{endTime} ({endDate.ToString("dd/MM", CultureInfo.InvariantCulture)})";

        return (startTime, $"{startPart} đến {endPart}");
    }
}
