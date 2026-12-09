using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Calendar;

/// <summary>Doc mot su kien theo id trong khong gian hien tai (US-12a AC 5, 9).</summary>
public sealed class GetEvent(ICalendarEventRepository repository)
{
    public async Task<EventDto> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var ev = await repository.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(EventRules.NotFoundMessage);
        return EventRules.ToDto(ev);
    }
}
