using StudyFlow.Application.Modules.Calendar.Ports;
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Calendar;

/// <summary>Xoa cung mot su kien trong khong gian hien tai (US-12a AC 6, 9).</summary>
public sealed class DeleteEvent(ICalendarEventRepository repository)
{
    public async Task HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var ev = await repository.FindAsync(id, cancellationToken)
            ?? throw new NotFoundException(EventRules.NotFoundMessage);

        await repository.DeleteAsync(ev, cancellationToken);
    }
}
