using StudyFlow.Application.Modules.Platform;
using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Tests.Platform;

internal sealed class FakeClock(DateTime utcNow) : IClock
{
    public DateTime UtcNow { get; set; } = utcNow;
}

internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SaveCount++;
        return Task.FromResult(0);
    }
}

internal sealed class FakeOwnerRepository : IOwnerRepository
{
    private readonly Dictionary<Guid, Owner> store = [];

    public IReadOnlyCollection<Owner> All => store.Values;

    public Task<Owner?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(store.GetValueOrDefault(id));

    public void Add(Owner owner) => store[owner.Id] = owner;
}

internal sealed class FakeCurrentOwner(Guid ownerId) : ICurrentOwner
{
    public Guid OwnerId { get; } = ownerId;
}
