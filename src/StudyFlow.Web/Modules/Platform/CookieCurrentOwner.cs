using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Web.Modules.Platform;

/// <summary>ICurrentOwner that: doc tu OwnerAccessor ma bo loc da dien tu cookie. Nguon DUY NHAT cua OwnerId (R1); Guid.Empty khi request chua co khong gian.</summary>
public sealed class CookieCurrentOwner(OwnerAccessor accessor) : ICurrentOwner
{
    public Guid OwnerId => accessor.OwnerId;
}
