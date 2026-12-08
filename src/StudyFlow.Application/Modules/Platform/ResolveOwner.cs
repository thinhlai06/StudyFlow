#pragma warning disable CS9113 // Khung kiem thu: bo khi hien thuc that.
using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Application.Modules.Platform;

/// <summary>Tim hoac tao khong gian theo cookie (AC 1, 2, 3, 10). LastSeenAt chi cap nhat khi cu hon 1 gio.</summary>
public sealed class ResolveOwner(IOwnerRepository owners, IUnitOfWork unitOfWork, IClock clock) : IOwnerResolver
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(1);

    public Task<OwnerResolution?> ResolveAsync(string? cookieValue, bool allowCreate, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}
