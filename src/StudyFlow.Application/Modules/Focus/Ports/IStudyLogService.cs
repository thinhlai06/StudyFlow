namespace StudyFlow.Application.Modules.Focus.Ports;

public interface IStudyLogService
{
    /// <summary>Records a session once per session key in the current space.</summary>
    /// <exception cref="Platform.Ports.ValidationFailedException">The request is invalid, even if the session key already exists.</exception>
    Task<RecordStudyLogResult> RecordAsync(RecordStudyLogRequest request, CancellationToken ct);

    /// <summary>Totals minutes by learning day over the inclusive range. Days without sessions are omitted.</summary>
    Task<IReadOnlyDictionary<DateOnly, int>> GetMinutesByDayAsync(DateOnly from, DateOnly toDay, CancellationToken ct);

    /// <summary>Groups minutes by learning day, Monday of the week, or lowercase subject ID. Unassigned subjects use an empty key.</summary>
    Task<StudySummaryResult> GetSummaryAsync(DateOnly from, DateOnly toDay, StudyGroupBy groupBy, CancellationToken ct);
}
