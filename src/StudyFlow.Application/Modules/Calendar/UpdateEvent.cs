using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Calendar;

/// <summary>Thay toan bo noi dung mot su kien (US-12a AC 5, 7, 9, 10, 13; US-14).</summary>
public sealed class UpdateEvent(
    ICalendarEventRepository repository,
    ISubjectLookup subjectLookup,
    IOwnerSettings ownerSettings)
{
    public async Task<EventDto> HandleAsync(Guid id, EventInput input, CancellationToken cancellationToken)
    {
        var ev = await repository.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(EventRules.NotFoundMessage);

        var settings = await ownerSettings.GetAsync(cancellationToken);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        var validated = await EventRules.ValidateAsync(input, subjectLookup, zone, cancellationToken);

        ev.Update(
            validated.Title,
            validated.StartUtc,
            validated.EndUtc,
            validated.AllDay,
            validated.SubjectId,
            validated.Note,
            validated.Rrule,
            zone);

        await repository.UpdateAsync(ev, cancellationToken);
        return EventRules.ToDto(ev);
    }
}
