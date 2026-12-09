using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Application.Modules.Subjects.Ports;

namespace StudyFlow.Application.Modules.Calendar;

/// <summary>Thay toan bo noi dung mot su kien (US-12a AC 5, 7, 9, 10, 13).</summary>
public sealed class UpdateEvent(ICalendarEventRepository repository, ISubjectLookup subjectLookup)
{
    public async Task<EventDto> HandleAsync(Guid id, EventInput input, CancellationToken cancellationToken)
    {
        var ev = await repository.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(EventRules.NotFoundMessage);

        var validated = await EventRules.ValidateAsync(input, subjectLookup, cancellationToken);

        ev.Update(
            validated.Title,
            validated.StartUtc,
            validated.EndUtc,
            validated.AllDay,
            validated.SubjectId,
            validated.Note);

        await repository.UpdateAsync(ev, cancellationToken);
        return EventRules.ToDto(ev);
    }
}
