namespace StudyFlow.Application.Modules.Platform.Ports;

/// <summary>Ket qua tim hoac tao khong gian cho mot request (US-02).</summary>
/// <param name="OwnerId">Khong gian cua request.</param>
/// <param name="IsNew">Server vua tao khong gian nay (cookie cu khong co, hoac khong khop khong gian nao).</param>
/// <param name="ShouldRefreshCookie">Can (dat lai) cookie: khong gian moi, hoac LastSeenAt cu hon 1 gio.</param>
public sealed record OwnerResolution(Guid OwnerId, bool IsNew, bool ShouldRefreshCookie);
