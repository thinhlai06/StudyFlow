using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Modules.Calendar;

internal static class EventRules
{
    public const int MaxEventsPerSpace = 2000;

    public const string LimitExceededMessage = "Đã đạt tối đa 2.000 sự kiện. Hãy xóa bớt sự kiện cũ.";

    public const string NotFoundMessage = "Sự kiện không tồn tại.";

    public static async Task<ValidatedEventInput> ValidateAsync(
        EventInput input,
        ISubjectLookup subjectLookup,
        TimeZoneInfo ownerTimeZone,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);

        var errors = new Dictionary<string, string[]>();

        var titleError = CalendarEvent.NormalizeTitle(input.Title, out var title);
        if (titleError is not null)
        {
            errors["title"] = [titleError];
        }

        var noteError = CalendarEvent.NormalizeNote(input.Note, out var note);
        if (noteError is not null)
        {
            errors["note"] = [noteError];
        }

        DateTime startUtc = default;
        DateTime endUtc = default;

        if (input.StartUtc is null)
        {
            errors["startUtc"] = ["Thời gian bắt đầu không được để trống."];
        }
        else
        {
            startUtc = DateTime.SpecifyKind(input.StartUtc.Value.UtcDateTime, DateTimeKind.Utc);
        }

        if (input.EndUtc is null)
        {
            errors["endUtc"] = ["Thời gian kết thúc không được để trống."];
        }
        else
        {
            endUtc = DateTime.SpecifyKind(input.EndUtc.Value.UtcDateTime, DateTimeKind.Utc);
        }

        if (input.StartUtc is not null && input.EndUtc is not null)
        {
            var (startError, endError) = CalendarEvent.ValidateTimeRange(startUtc, endUtc, input.AllDay);
            if (startError is not null)
            {
                errors["startUtc"] = [startError];
            }

            if (endError is not null)
            {
                errors["endUtc"] = [endError];
            }
        }

        if (input.PlanId is not null)
        {
            errors["planId"] = ["Chưa hỗ trợ."];
        }

        string? normalizedRrule = null;
        if (input.Rrule is not null)
        {
            if (!WeeklyRrule.TryParse(input.Rrule, out var parsedRule, out var parseError))
            {
                errors["rrule"] = [parseError!];
            }
            else if (input.StartUtc is not null && !errors.ContainsKey("startUtc"))
            {
                var rangeError = parsedRule!.ValidateAgainstStart(startUtc, input.AllDay, ownerTimeZone);
                if (rangeError is not null)
                {
                    errors["rrule"] = [rangeError];
                }
                else
                {
                    normalizedRrule = parsedRule.ToRruleString();
                }
            }
        }

        if (input.SubjectId is Guid subjectId && !await subjectLookup.ExistsAsync(subjectId, cancellationToken))
        {
            errors["subjectId"] = ["Môn không tồn tại."];
        }

        if (errors.Count > 0)
        {
            throw new ValidationFailedException(errors);
        }

        return new ValidatedEventInput(title, startUtc, endUtc, input.AllDay, input.SubjectId, note, normalizedRrule);
    }

    public static EventDto ToDto(CalendarEvent ev) =>
        new(
            ev.Id,
            ev.Title,
            DateTime.SpecifyKind(ev.StartUtc, DateTimeKind.Utc),
            DateTime.SpecifyKind(ev.EndUtc, DateTimeKind.Utc),
            ev.AllDay,
            ev.SubjectId,
            ev.PlanId,
            ev.Rrule,
            ev.Note);

    internal sealed record ValidatedEventInput(
        string Title,
        DateTime StartUtc,
        DateTime EndUtc,
        bool AllDay,
        Guid? SubjectId,
        string? Note,
        string? Rrule);
}
