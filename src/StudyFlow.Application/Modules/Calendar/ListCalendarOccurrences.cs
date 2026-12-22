using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Modules.Calendar;

/// <summary>US-11, US-14: liet ke cac lan xuat hien su kien (da mo rong lap theo mui gio chu so huu) trong khoang [startUtc, endUtc) kem mau/ten mon.</summary>
public sealed class ListCalendarOccurrences(
    ICalendarEventRepository repository,
    ISubjectLookup subjectLookup,
    IOwnerSettings ownerSettings)
{
    public static readonly TimeSpan MaxRange = TimeSpan.FromDays(400);

    public async Task<IReadOnlyList<EventOccurrenceDto>> HandleAsync(
        DateTime? startUtc,
        DateTime? endUtc,
        CancellationToken cancellationToken)
    {
        var (start, end) = ValidateRange(startUtc, endUtc);

        var events = await repository.ListInRangeAsync(start, end, cancellationToken);
        if (events.Count == 0)
        {
            return [];
        }

        var settings = await ownerSettings.GetAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);

        var expanded = events
            .SelectMany(e => WeeklyRrule.Expand(e, start, end, zone))
            .OrderBy(o => o.StartUtc)
            .ThenBy(o => o.Source.Id)
            .ToList();

        if (expanded.Count == 0)
        {
            return [];
        }

        var subjectIds = expanded
            .Where(o => o.Source.SubjectId.HasValue)
            .Select(o => o.Source.SubjectId!.Value)
            .Distinct()
            .ToArray();

        IReadOnlyDictionary<Guid, SubjectRef> subjects = subjectIds.Length > 0
            ? await subjectLookup.GetManyAsync(subjectIds, cancellationToken)
            : new Dictionary<Guid, SubjectRef>();

        var overlappingIndices = CalendarOccurrence.FindOverlappingIndices(expanded);

        var results = new List<EventOccurrenceDto>(expanded.Count);
        for (var i = 0; i < expanded.Count; i++)
        {
            var occ = expanded[i];
            var ev = occ.Source;
            SubjectRef? subject = ev.SubjectId.HasValue && subjects.TryGetValue(ev.SubjectId.Value, out var found)
                ? found
                : null;

            results.Add(new EventOccurrenceDto(
                EventId: ev.Id,
                Title: ev.Title,
                StartUtc: occ.StartUtc,
                EndUtc: occ.EndUtc,
                AllDay: ev.AllDay,
                Recurring: occ.Recurring,
                SubjectId: ev.SubjectId,
                SubjectName: subject?.Name,
                ColorHex: subject?.ColorHex,
                Note: ev.Note,
                Overlaps: overlappingIndices.Contains(i),
                Rrule: ev.Rrule));
        }

        return results;
    }

    private static (DateTime Start, DateTime End) ValidateRange(DateTime? startUtc, DateTime? endUtc)
    {
        var errors = new Dictionary<string, string[]>();

        if (startUtc is null)
        {
            errors["start"] = ["Thiếu thời điểm bắt đầu (start)."];
        }
        else if (startUtc.Value.Kind != DateTimeKind.Utc)
        {
            errors["start"] = ["Thời điểm bắt đầu phải ở múi giờ UTC (ISO 8601 kết thúc bằng Z)."];
        }

        if (endUtc is null)
        {
            errors["end"] = ["Thiếu thời điểm kết thúc (end)."];
        }
        else if (endUtc.Value.Kind != DateTimeKind.Utc)
        {
            errors["end"] = ["Thời điểm kết thúc phải ở múi giờ UTC (ISO 8601 kết thúc bằng Z)."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        var start = startUtc!.Value;
        var end = endUtc!.Value;

        if (start >= end)
        {
            throw new ValidationFailedException("end", "Thời điểm kết thúc phải sau thời điểm bắt đầu.");
        }

        if (end - start > MaxRange)
        {
            throw new ValidationFailedException("end", "Khoảng thời gian xem tối đa 400 ngày.");
        }

        return (start, end);
    }
}
