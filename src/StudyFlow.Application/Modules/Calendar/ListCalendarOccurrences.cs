using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Calendar;

/// <summary>US-11: liet ke cac lan xuat hien su kien trong khoang [startUtc, endUtc) kem mau va ten mon tu ISubjectLookup.</summary>
public sealed class ListCalendarOccurrences(
    ICalendarEventRepository repository,
    ISubjectLookup subjectLookup)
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

        var subjectIds = events
            .Where(e => e.SubjectId.HasValue)
            .Select(e => e.SubjectId!.Value)
            .Distinct()
            .ToArray();

        IReadOnlyDictionary<Guid, SubjectRef> subjects = subjectIds.Length > 0
            ? await subjectLookup.GetManyAsync(subjectIds, cancellationToken)
            : new Dictionary<Guid, SubjectRef>();

        var overlappingIds = StudyFlow.Domain.Modules.Calendar.CalendarEvent.FindOverlappingIds(events);

        return events
            .OrderBy(e => e.StartUtc)
            .ThenBy(e => e.Id)
            .Select(e =>
            {
                SubjectRef? subject = e.SubjectId.HasValue && subjects.TryGetValue(e.SubjectId.Value, out var found)
                    ? found
                    : null;

                return new EventOccurrenceDto(
                    EventId: e.Id,
                    Title: e.Title,
                    StartUtc: e.StartUtc,
                    EndUtc: e.EndUtc,
                    AllDay: e.AllDay,
                    Recurring: false,
                    SubjectId: e.SubjectId,
                    SubjectName: subject?.Name,
                    ColorHex: subject?.ColorHex,
                    Note: e.Note,
                    Overlaps: overlappingIds.Contains(e.Id));
            })
            .ToList();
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
