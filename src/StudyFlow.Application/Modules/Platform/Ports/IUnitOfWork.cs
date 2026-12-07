namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Luu cac thay doi cua use case trong mot giao dich. Hien thuc la AppDbContext.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
