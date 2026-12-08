using Microsoft.EntityFrameworkCore;
using StudyFlow.Application.Modules.Platform;
using StudyFlow.Domain.Modules.Platform;
using StudyFlow.Infrastructure.Persistence;

namespace StudyFlow.Infrastructure.Modules.Platform;

/// <summary>Doc va ghi bang Owners. Owners khong co OwnerId nen khong chiu Global Query Filter; viec luu di qua IUnitOfWork (AppDbContext).</summary>
internal sealed class OwnerRepository(AppDbContext db) : IOwnerRepository
{
    public async Task<Owner?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Set<Owner>().FindAsync([id], cancellationToken);

    public void Add(Owner owner) => db.Set<Owner>().Add(owner);
}
