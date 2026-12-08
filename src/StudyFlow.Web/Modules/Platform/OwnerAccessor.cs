namespace StudyFlow.Web.Modules.Platform;

/// <summary>
/// Giu khong gian cua request hien tai (scoped). Chi OwnerResourceFilter ghi; CookieCurrentOwner doc.
/// <see cref="IsNew"/> cho giao dien biet server vua tao khong gian (gui mui gio, hien modal chao hoac banner).
/// </summary>
public sealed class OwnerAccessor
{
    public Guid OwnerId { get; private set; }

    public bool IsNew { get; private set; }

    internal void Set(Guid ownerId, bool isNew)
    {
        OwnerId = ownerId;
        IsNew = isNew;
    }
}
