using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Modules.Platform;

/// <summary>Rieng cua module Platform (khong nam trong Ports). Hien thuc o Infrastructure; luu qua IUnitOfWork.</summary>
public interface IOwnerRepository
{
    Task<Owner?> FindAsync(Guid id, CancellationToken cancellationToken);

    void Add(Owner owner);
}
