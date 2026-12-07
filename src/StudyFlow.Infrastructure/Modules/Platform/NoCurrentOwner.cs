using StudyFlow.Application.Modules.Platform.Ports;

namespace StudyFlow.Infrastructure.Modules.Platform;

/// <summary>
/// Mac dinh khi chua co hien thuc doc cookie (US-02): khong khong gian nao, nen moi truy van tra rong va khong ghi duoc.
/// Web dang ky ICurrentOwner that o US-02 (dang ky sau thi duoc dung thay the nay).
/// </summary>
public sealed class NoCurrentOwner : ICurrentOwner
{
    public Guid OwnerId => Guid.Empty;
}
