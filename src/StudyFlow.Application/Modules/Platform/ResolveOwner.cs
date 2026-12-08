using StudyFlow.Application.Modules.Platform.Ports;
using StudyFlow.Domain.Modules.Platform;

namespace StudyFlow.Application.Modules.Platform;

/// <summary>Tim hoac tao khong gian theo cookie (AC 1, 2, 3, 10). LastSeenAt chi cap nhat khi cu hon 1 gio.</summary>
public sealed class ResolveOwner(IOwnerRepository owners, IUnitOfWork unitOfWork, IClock clock) : IOwnerResolver
{
    public static readonly TimeSpan RefreshInterval = TimeSpan.FromHours(1);

    public async Task<OwnerResolution?> ResolveAsync(string? cookieValue, bool allowCreate, CancellationToken cancellationToken)
    {
        var now = clock.UtcNow;

        if (OwnerCookie.TryParse(cookieValue, out var knownId))
        {
            var owner = await owners.FindAsync(knownId, cancellationToken);
            if (owner is not null)
            {
                if (now - owner.LastSeenAt <= RefreshInterval)
                {
                    return new OwnerResolution(owner.Id, IsNew: false, ShouldRefreshCookie: false);
                }

                owner.MarkSeen(now);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return new OwnerResolution(owner.Id, IsNew: false, ShouldRefreshCookie: true);
            }
        }

        if (!allowCreate)
        {
            return null;
        }

        // Id luon do server sinh; khong bao gio dung gia tri client gui (R1).
        var created = new Owner(OwnerCookie.NewId(), now);
        owners.Add(created);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new OwnerResolution(created.Id, IsNew: true, ShouldRefreshCookie: true);
    }
}
