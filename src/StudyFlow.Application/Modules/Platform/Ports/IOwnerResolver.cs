namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Tim hoac tao khong gian theo gia tri cookie. Chi lop Web (bo loc) goi; Id moi luon do server sinh, khong bao gio dung gia tri client gui (R1).</summary>
public interface IOwnerResolver
{
    /// <param name="cookieValue">Gia tri cookie studyflow_owner, co the null hoac rac.</param>
    /// <param name="allowCreate">Cho phep tao khong gian moi khi khong tim thay.</param>
    /// <returns>Null khi khong tim thay va khong duoc tao.</returns>
    Task<OwnerResolution?> ResolveAsync(string? cookieValue, bool allowCreate, CancellationToken cancellationToken);
}
