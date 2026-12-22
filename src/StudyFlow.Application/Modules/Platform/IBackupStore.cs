namespace StudyFlow.Application.Modules.Platform;

public interface IBackupStore
{
    Task<BackupStatusDto> GetStatusAsync(CancellationToken ct);

    Task<BackupDocument> ExportAsync(CancellationToken ct);

    Task ReplaceAllAsync(BackupDocument remapped, CancellationToken ct);

    Task EraseAllAsync(CancellationToken ct);
}
