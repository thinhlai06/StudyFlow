using StudyFlow.Domain.Modules.Focus;

namespace StudyFlow.Application.Modules.Focus;

public interface IStudyLogRepository
{
    Task<(StudyLog Entry, bool Created)> AddOnceAsync(StudyLog entry, CancellationToken cancellationToken);

    Task<IReadOnlyList<StudyLogSample>> ListAsync(
        DateTime startUtc, DateTime? endUtcExclusive, CancellationToken cancellationToken);
}
