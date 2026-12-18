using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;
using StudyFlow.Domain.Modules.Calendar;

namespace StudyFlow.Application.Modules.Calendar;

/// <summary>Tao su kien moi (US-12a AC 2, 3, 4, 7, 8, 10, 13; US-14).</summary>
public sealed class CreateEvent(
    ICalendarEventRepository repository,
    ISubjectLookup subjectLookup,
    IOwnerSettings ownerSettings)
{
    public async Task<EventDto> HandleAsync(EventInput input, CancellationToken cancellationToken)
    {
        var settings = await ownerSettings.GetAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        var validated = await EventRules.ValidateAsync(input, subjectLookup, zone, cancellationToken);

        var count = await repository.CountAsync(cancellationToken);
        if (count >= EventRules.MaxEventsPerSpace)
        {
            throw new LimitExceededException(EventRules.LimitExceededMessage);
        }

        var ev = CalendarEvent.Create(
            validated.Title,
            validated.StartUtc,
            validated.EndUtc,
            validated.AllDay,
            validated.SubjectId,
            validated.Note,
            validated.Rrule,
            zone);

        await repository.AddAsync(ev, cancellationToken);
        return EventRules.ToDto(ev);
    }
}
