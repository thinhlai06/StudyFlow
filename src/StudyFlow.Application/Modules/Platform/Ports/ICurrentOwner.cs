namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>
/// Nguon DUY NHAT cua OwnerId (R1). Hien thuc o Web (doc cookie); khong bao gio lay OwnerId tu query, body hay header.
/// <see cref="OwnerId"/> la <see cref="Guid.Empty"/> khi request chua co khong gian: moi truy van khi do tra rong va
/// khong the ghi du lieu.
/// </summary>
public interface ICurrentOwner
{
    Guid OwnerId { get; }
}
