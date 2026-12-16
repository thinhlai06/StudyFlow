namespace StudyFlow.Application.Modules.Tasks.Ports;

public interface ITaskLookup
{
    Task<bool> ExistsAsync(Guid taskId, CancellationToken ct);
}
